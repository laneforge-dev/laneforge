using Laneforge.Agents.Common.Sessions;

namespace Laneforge.Agents.Codex.AppServer;

internal abstract class CodexTransport : IAsyncDisposable
{
    public abstract CodexTransportKind Kind { get; }

    public abstract ValueTask SendAsync(ReadOnlyMemory<byte> message, CancellationToken cancellationToken);

    public abstract IAsyncEnumerable<IPooledBuffer<byte>> ReceiveAsync(CancellationToken cancellationToken);

    public abstract Task<AgentExit> WaitForExitAsync(CancellationToken cancellationToken);

    public abstract Task<AgentExit> CloseAsync(TimeSpan timeout, CancellationToken cancellationToken);

    public abstract ValueTask DisposeAsync();
}
