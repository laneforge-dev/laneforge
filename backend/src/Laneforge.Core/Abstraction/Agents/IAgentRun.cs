using System.Threading.Channels;

namespace Laneforge.Core.Abstraction.Agents;

internal interface IAgentRun : IAsyncDisposable
{
    ChannelReader<AgentEvent> Events { get; }

    string? ExternalSessionId { get; }

    bool HasExited { get; }

    Task SendAsync(string prompt, CancellationToken cancellationToken);

    Task InterruptAsync(CancellationToken cancellationToken);

    Task RespondAsync(string requestId, PendingInputAnswer answer, CancellationToken cancellationToken);

    Task StopAsync(CancellationToken cancellationToken);
}
