namespace Laneforge.Agents.Abstraction.Parts;

public interface IAgentLiveSessions
{
    Task<bool> IsHeldAsync(string externalSessionId, AgentSettings settings, CancellationToken cancellationToken);
    Task DeliverAsync(string externalSessionId, QueuedMessage message, AgentSettings settings, CancellationToken cancellationToken);
    Task<IAgentSession> AttachAsync(string externalSessionId, AgentSessionOptions options, CancellationToken cancellationToken);
}
