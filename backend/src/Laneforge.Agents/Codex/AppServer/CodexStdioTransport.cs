using Laneforge.Agents.Common.Sessions;

namespace Laneforge.Agents.Codex.AppServer;

internal sealed class CodexStdioTransport(AgentProcess process) : CodexTransport
{
    public override CodexTransportKind Kind => CodexTransportKind.Stdio;

    public override ValueTask SendAsync(ReadOnlyMemory<byte> message, CancellationToken cancellationToken) =>
        process.WriteLineAsync(message, CodexAgent.Id, cancellationToken);

    public override IAsyncEnumerable<IPooledBuffer<byte>> ReceiveAsync(CancellationToken cancellationToken) =>
        process.ReadLinesAsync(cancellationToken);

    public override Task<AgentExit> WaitForExitAsync(CancellationToken cancellationToken) => process.WaitForExitAsync(cancellationToken);

    public override Task<AgentExit> CloseAsync(TimeSpan timeout, CancellationToken cancellationToken) =>
        process.StopAsync(timeout, cancellationToken);

    public override ValueTask DisposeAsync() => process.DisposeAsync();
}
