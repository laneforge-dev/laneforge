using System.Diagnostics;
using System.Text.RegularExpressions;
using System.Threading.Channels;

namespace Laneforge.Core.Agents.Common;

internal abstract partial class AgentProcessRun : IAgentRun
{
    internal const int EventCapacity = 256;
    private const int StandardErrorLines = 20;

    private readonly TimeSpan _stopTimeout;
    private readonly Channel<AgentEvent> _events = Channel.CreateBounded<AgentEvent>(
        new BoundedChannelOptions(EventCapacity)
        {
            FullMode = BoundedChannelFullMode.Wait,
            SingleReader = true,
            SingleWriter = true
        });
    private readonly SemaphoreSlim _writeLock = new(1, 1);
    private readonly CancellationTokenSource _pumpCancellation = new();
    private readonly Queue<string> _standardError = new();
    private Task _pump = null!;
    private volatile bool _stopRequested;
    private volatile bool _inputClosed;

    protected AgentProcessRun(Process process, TimeSpan stopTimeout)
    {
        Process = process;
        _stopTimeout = stopTimeout;
    }

    public ChannelReader<AgentEvent> Events => _events.Reader;

    public abstract string? ExternalSessionId { get; }

    public bool HasExited => _pump.IsCompleted;

    protected Process Process { get; }

    protected abstract string ExitedWithCodePrefix { get; }

    protected abstract string NotRunningMessage { get; }

    public abstract Task SendAsync(AgentPrompt prompt, CancellationToken cancellationToken);

    public abstract Task InterruptAsync(CancellationToken cancellationToken);

    public virtual Task RespondAsync(string requestId, PendingInputAnswer answer, CancellationToken cancellationToken) =>
        Task.CompletedTask;

    public async Task StopAsync(CancellationToken cancellationToken)
    {
        _stopRequested = true;
        await InterruptOnStopAsync(cancellationToken);

        await CloseInputAsync();

        try
        {
            await Process.WaitForExitAsync(cancellationToken).WaitAsync(_stopTimeout, cancellationToken);
        }
        catch (TimeoutException)
        {
            Kill();
        }

        await _pump.WaitAsync(cancellationToken);
    }

    public void Terminate()
    {
        _stopRequested = true;
        Kill();
    }

    public async ValueTask DisposeAsync()
    {
        if (!_pump.IsCompleted)
        {
            _stopRequested = true;
            await _pumpCancellation.CancelAsync();
            Kill();
            await _pump;
        }

        Process.Dispose();
        _pumpCancellation.Dispose();
        _writeLock.Dispose();
    }

    protected void StartPump()
    {
        _pump = Task.Run(PumpAsync);
    }

    protected abstract Task HandleLineAsync(string line);

    protected abstract Task InterruptOnStopAsync(CancellationToken cancellationToken);

    protected virtual void OnPumpCompleted()
    {
    }

    protected ValueTask EmitAsync(AgentEvent agentEvent) =>
        _events.Writer.WriteAsync(agentEvent, _pumpCancellation.Token);

    protected async Task WriteLineAsync(string line, CancellationToken cancellationToken)
    {
        if (!await TryWriteLineAsync(() => line, cancellationToken))
        {
            throw new InvalidOperationException(NotRunningMessage);
        }
    }

    protected async Task<bool> TryWriteLineAsync(Func<string> createLine, CancellationToken cancellationToken)
    {
        await _writeLock.WaitAsync(cancellationToken);
        try
        {
            if (_inputClosed || Process.HasExited)
            {
                return false;
            }

            await Process.StandardInput.WriteLineAsync(createLine().AsMemory(), cancellationToken);
            await Process.StandardInput.FlushAsync(cancellationToken);
            return true;
        }
        finally
        {
            _writeLock.Release();
        }
    }

    protected string StandardErrorTail()
    {
        lock (_standardError)
        {
            return CleanTerminalText(string.Join('\n', _standardError));
        }
    }

    internal static string CleanTerminalText(string text) => AnsiEscape().Replace(text, string.Empty);

    [GeneratedRegex(@"\x1B\[[0-?]*[ -/]*[@-~]", RegexOptions.CultureInvariant)]
    private static partial Regex AnsiEscape();

    private async Task PumpAsync()
    {
        var standardErrorTask = ReadStandardErrorAsync();
        try
        {
            while (await Process.StandardOutput.ReadLineAsync() is { } line)
            {
                await HandleLineAsync(line);
            }

            await Process.WaitForExitAsync();
            await standardErrorTask;

            if (_stopRequested || Process.ExitCode == 0)
            {
                await EmitAsync(new AgentEvent(AgentEventKind.Status, Status: AgentSessionStatus.Stopped, ExternalSessionId: ExternalSessionId));
            }
            else
            {
                await EmitAsync(new AgentEvent(
                    AgentEventKind.Error,
                    Text: $"{ExitedWithCodePrefix} {Process.ExitCode}. {StandardErrorTail()}".Trim(),
                    IsError: true));
                await EmitAsync(new AgentEvent(AgentEventKind.Status, Status: AgentSessionStatus.Failed, ExternalSessionId: ExternalSessionId));
            }
        }
        catch (Exception exception) when (exception is IOException or InvalidOperationException)
        {
            await EmitAsync(new AgentEvent(AgentEventKind.Error, Text: exception.Message, IsError: true));
            await EmitAsync(new AgentEvent(AgentEventKind.Status, Status: AgentSessionStatus.Failed, ExternalSessionId: ExternalSessionId));
        }
        catch (OperationCanceledException) when (_pumpCancellation.IsCancellationRequested)
        {
        }
        finally
        {
            _inputClosed = true;
            OnPumpCompleted();
            _events.Writer.TryComplete();
        }
    }

    private async Task ReadStandardErrorAsync()
    {
        while (await Process.StandardError.ReadLineAsync() is { } line)
        {
            lock (_standardError)
            {
                _standardError.Enqueue(line);
                if (_standardError.Count > StandardErrorLines)
                {
                    _standardError.Dequeue();
                }
            }
        }
    }

    private async Task CloseInputAsync()
    {
        await _writeLock.WaitAsync();
        try
        {
            if (!_inputClosed)
            {
                _inputClosed = true;
                Process.StandardInput.Close();
            }
        }
        catch (IOException)
        {
        }
        finally
        {
            _writeLock.Release();
        }
    }

    private void Kill()
    {
        try
        {
            if (!Process.HasExited)
            {
                Process.Kill(entireProcessTree: true);
            }
        }
        catch (InvalidOperationException)
        {
        }
    }
}
