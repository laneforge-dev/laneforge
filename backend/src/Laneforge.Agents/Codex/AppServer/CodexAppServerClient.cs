using System.Collections.Concurrent;
using System.Net.WebSockets;
using System.Text.Json.Serialization.Metadata;
using System.Threading.Channels;
using Laneforge.Agents.Codex.Parsing;
using Laneforge.Agents.Common.Sessions;

namespace Laneforge.Agents.Codex.AppServer;

internal sealed class CodexAppServerClient : IAsyncDisposable
{
    private readonly CodexTransport _transport;
    private readonly IBufferPool _pool;
    private readonly TimeProvider _time;
    private readonly CodexOptions _options;
    private readonly ConcurrentDictionary<long, TaskCompletionSource<CodexResponse>> _pending = new();
    private readonly Channel<CodexIncoming> _incoming = Channel.CreateBounded<CodexIncoming>(
        new BoundedChannelOptions(256) { SingleReader = true, SingleWriter = true, FullMode = BoundedChannelFullMode.Wait });
    private readonly CancellationTokenSource _stop = new();
    private Task _pump = Task.CompletedTask;
    private long _nextId;
    private int _disposed;
    private int _reading;

    private CodexAppServerClient(CodexTransport transport, IBufferPool pool, TimeProvider time, CodexOptions options)
    {
        _transport = transport;
        _pool = pool;
        _time = time;
        _options = options;
    }

    public CodexTransportKind Transport => _transport.Kind;

    public AgentExit Exit { get; private set; } = AgentExit.Exited(0, string.Empty);

    public static async Task<CodexAppServerClient> OpenAsync(CodexTransport transport, IBufferPool pool, TimeProvider time, CodexOptions options, CancellationToken cancellationToken)
    {
        var client = new CodexAppServerClient(transport, pool, time, options);
        client._pump = Task.Run(client.PumpAsync, CancellationToken.None);
        try
        {
            using var initialized = await client.RequestAsync(CodexMethods.Initialize, CodexMessages.ClientInfo, CodexJsonContext.Default.InitializeParams, cancellationToken);
            await client.NotifyAsync(CodexMethods.Initialized, cancellationToken);
            return client;
        }
        catch
        {
            await client.DisposeAsync();
            throw;
        }
    }

    public async Task<CodexResponse> RequestAsync<TParams>(string method, TParams parameters, JsonTypeInfo<TParams> typeInfo, CancellationToken cancellationToken)
    {
        var id = Interlocked.Increment(ref _nextId);
        var completion = new TaskCompletionSource<CodexResponse>(TaskCreationOptions.RunContinuationsAsynchronously);
        _pending[id] = completion;
        var started = _time.GetTimestamp();
        try
        {
            using (var message = CodexMessages.Request(_pool, id, method, parameters, typeInfo))
            {
                await _transport.SendAsync(message.Written, cancellationToken);
            }

            return await completion.Task.WaitAsync(_options.RequestTimeout, _time, cancellationToken);
        }
        catch (TimeoutException exception)
        {
            throw new CodexRpcException(null, $"Codex did not answer '{method}' in time.", new AgentFailure(AgentFailureReason.TimedOut, Subject: method), exception);
        }
        catch (IOException exception)
        {
            throw new CodexRpcException(null, $"Codex closed the connection during '{method}': {exception.Message}", new AgentFailure(AgentFailureReason.ConnectionClosed, exception.Message, method), exception);
        }
        finally
        {
            _pending.TryRemove(id, out _);
            AgentsMetrics.RpcCompleted(method, _transport.Kind == CodexTransportKind.Daemon ? "daemon" : "stdio", _time.GetElapsedTime(started));
        }
    }

    public async ValueTask NotifyAsync(string method, CancellationToken cancellationToken)
    {
        using var message = CodexMessages.Notification(_pool, method);
        await _transport.SendAsync(message.Written, cancellationToken);
    }

    public async ValueTask RespondAsync(CodexRequestId id, CodexReply reply, CancellationToken cancellationToken)
    {
        using var message = CodexMessages.Reply(_pool, id, reply);
        await _transport.SendAsync(message.Written, cancellationToken);
    }

    public IAsyncEnumerable<CodexIncoming> ReadAsync(CancellationToken cancellationToken)
    {
        Volatile.Write(ref _reading, 1);
        return _incoming.Reader.ReadAllAsync(cancellationToken);
    }

    public async Task<AgentExit> WaitForExitAsync(CancellationToken cancellationToken)
    {
        await _pump.WaitAsync(cancellationToken).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        if (Exit.ConnectionLost)
        {
            return Exit;
        }

        Exit = await _transport.WaitForExitAsync(cancellationToken);
        return Exit;
    }

    public async Task<AgentExit> CloseAsync(CancellationToken cancellationToken)
    {
        var exit = await _transport.CloseAsync(_options.StopTimeout, cancellationToken);
        await _pump.WaitAsync(_options.StopTimeout, _time, cancellationToken).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        if (!exit.ConnectionLost || Exit.IsClean)
        {
            Exit = exit;
        }

        return Exit;
    }

    public async ValueTask DisposeAsync()
    {
        if (Interlocked.Exchange(ref _disposed, 1) == 1)
        {
            return;
        }

        await _stop.CancelAsync();
        await _transport.DisposeAsync();
        await _pump.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        while (_incoming.Reader.TryRead(out var incoming))
        {
            incoming.Dispose();
        }

        _stop.Dispose();
    }

    private async ValueTask QueueAsync(CodexIncoming incoming)
    {
        if (Volatile.Read(ref _reading) == 1)
        {
            await _incoming.Writer.WriteAsync(incoming, _stop.Token);
        }
        else if (!_incoming.Writer.TryWrite(incoming))
        {
            incoming.Dispose();
        }
    }

    private async Task PumpAsync()
    {
        try
        {
            await foreach (var message in _transport.ReceiveAsync(_stop.Token))
            {
                var envelope = CodexEnvelope.Read(message.WrittenSpan);
                switch (envelope.Kind)
                {
                    case CodexEnvelopeKind.Response when _pending.TryRemove(envelope.ResponseId, out var completion):
                        if (!completion.TrySetResult(new CodexResponse(envelope, message)))
                        {
                            message.Dispose();
                        }

                        break;
                    case CodexEnvelopeKind.ErrorResponse when _pending.TryRemove(envelope.ResponseId, out var failed):
                        failed.TrySetException(CodexRpcException.From(envelope, message.WrittenSpan));
                        message.Dispose();
                        break;
                    case CodexEnvelopeKind.ServerRequest:
                    case CodexEnvelopeKind.Notification when envelope.Method != CodexMethod.Unknown:
                        await QueueAsync(new CodexIncoming(envelope, message));
                        break;
                    default:
                        message.Dispose();
                        break;
                }
            }
        }
        catch (Exception exception) when (exception is IOException or InvalidDataException or WebSocketException or ProcessLineTooLongException)
        {
            Exit = AgentExit.Lost(exception.Message);
        }
        catch (OperationCanceledException) when (_stop.IsCancellationRequested)
        {
        }
        finally
        {
            foreach (var pending in _pending.Values)
            {
                pending.TrySetException(new CodexRpcException(null, "The Codex app-server connection closed.", new AgentFailure(AgentFailureReason.ConnectionClosed)));
            }

            _incoming.Writer.TryComplete();
        }
    }
}
