namespace Laneforge.Agents.Abstraction.Parts;

public interface IAgentInstallation
{
    Task<AgentReadiness> InspectAsync(AgentSettings settings, CancellationToken cancellationToken);
}
