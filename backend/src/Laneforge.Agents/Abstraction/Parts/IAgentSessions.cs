namespace Laneforge.Agents.Abstraction.Parts;

public interface IAgentSessions
{
    Task<IAgentSession> StartAsync(AgentSessionOptions options, CancellationToken cancellationToken);
    Task<IAgentSession> ResumeAsync(string externalSessionId, AgentSessionOptions options, CancellationToken cancellationToken);
    Task<IAgentSession> ForkAsync(string externalSessionId, AgentSessionOptions options, CancellationToken cancellationToken);
}
