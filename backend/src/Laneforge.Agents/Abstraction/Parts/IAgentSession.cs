namespace Laneforge.Agents.Abstraction.Parts;

public interface IAgentSession : IAsyncDisposable
{
    string? ExternalSessionId { get; }
    IAsyncEnumerable<AgentEvent> Events(CancellationToken cancellationToken);
    Task<SentPrompt> SendAsync(AgentPrompt prompt, CancellationToken cancellationToken);
    Task RespondAsync(string requestId, PendingInputAnswer answer, CancellationToken cancellationToken);
    Task InterruptAsync(CancellationToken cancellationToken);
    Task StopAsync(CancellationToken cancellationToken);
}
