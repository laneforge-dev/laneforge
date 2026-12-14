using System.Net.Sockets;
using System.Net.WebSockets;
using System.Runtime.CompilerServices;
using Laneforge.Agents.Common.Sessions;

namespace Laneforge.Agents.Codex.AppServer;

internal sealed class CodexDaemonTransport : CodexTransport
{
    private const int FrameBytes = 16 * 1024;
    private const int MaxMessageBytes = 16 * 1024 * 1024;

    private readonly Socket _socket;
    private readonly WebSocket _webSocket;
    private readonly IBufferPool _pool;
    private readonly SemaphoreSlim _sendLock = new(1, 1);
    private AgentExit _exit = AgentExit.Exited(0, string.Empty);

    private CodexDaemonTransport(Socket socket, WebSocket webSocket, IBufferPool pool)
    {
        _socket = socket;
        _webSocket = webSocket;
        _pool = pool;
    }

    public override CodexTransportKind Kind => CodexTransportKind.Daemon;

    public static async Task<CodexDaemonTransport> ConnectAsync(string socketPath, IBufferPool pool, TimeSpan timeout, CancellationToken cancellationToken)
    {
        var socket = new Socket(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
        try
        {
            using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            deadline.CancelAfter(timeout);
            await socket.ConnectAsync(new UnixDomainSocketEndPoint(socketPath), deadline.Token);
            var stream = new NetworkStream(socket, ownsSocket: false);
            await CodexWebSocketHandshake.RunAsync(stream, deadline.Token);
            var webSocket = WebSocket.CreateFromStream(stream, new WebSocketCreationOptions { IsServer = false, KeepAliveInterval = TimeSpan.Zero });
            return new CodexDaemonTransport(socket, webSocket, pool);
        }
        catch (Exception exception) when (exception is SocketException or IOException or WebSocketException
                                              || exception is OperationCanceledException && !cancellationToken.IsCancellationRequested)
        {
            socket.Dispose();
            throw new CodexDaemonUnavailableException(socketPath, exception);
        }
    }

    public override async ValueTask SendAsync(ReadOnlyMemory<byte> message, CancellationToken cancellationToken)
    {
        await _sendLock.WaitAsync(cancellationToken);
        try
        {
            await _webSocket.SendAsync(message, WebSocketMessageType.Text, endOfMessage: true, cancellationToken);
        }
        catch (WebSocketException exception)
        {
            throw new IOException(exception.Message, exception);
        }
        finally
        {
            _sendLock.Release();
        }
    }

    public override async IAsyncEnumerable<IPooledBuffer<byte>> ReceiveAsync([EnumeratorCancellation] CancellationToken cancellationToken)
    {
        while (_webSocket.State is WebSocketState.Open or WebSocketState.CloseSent)
        {
            var message = _pool.Rent<byte>(FrameBytes);
            bool received;
            try
            {
                received = await ReceiveMessageAsync(message, cancellationToken);
            }
            catch
            {
                message.Dispose();
                throw;
            }

            if (!received)
            {
                message.Dispose();
                yield break;
            }

            yield return message;
        }
    }

    public override Task<AgentExit> WaitForExitAsync(CancellationToken cancellationToken) => Task.FromResult(_exit);

    public override async Task<AgentExit> CloseAsync(TimeSpan timeout, CancellationToken cancellationToken)
    {
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(timeout);
        try
        {
            if (_webSocket.State == WebSocketState.Open)
            {
                await _webSocket.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, null, deadline.Token);
            }
        }
        catch (Exception exception) when (exception is WebSocketException or OperationCanceledException or IOException)
        {
        }

        return _exit;
    }

    public override ValueTask DisposeAsync()
    {
        _webSocket.Dispose();
        _socket.Dispose();
        _sendLock.Dispose();
        return ValueTask.CompletedTask;
    }

    private async Task<bool> ReceiveMessageAsync(IPooledBuffer<byte> message, CancellationToken cancellationToken)
    {
        try
        {
            while (true)
            {
                var result = await _webSocket.ReceiveAsync(message.GetMemory(FrameBytes), cancellationToken);
                if (result.MessageType == WebSocketMessageType.Close)
                {
                    return false;
                }

                message.Advance(result.Count);
                if (message.Length > MaxMessageBytes)
                {
                    throw new InvalidDataException($"A Codex message is larger than {MaxMessageBytes} bytes.");
                }

                if (result.EndOfMessage)
                {
                    return true;
                }
            }
        }
        catch (WebSocketException exception)
        {
            _exit = AgentExit.Lost(exception.Message);
            return false;
        }
    }
}
