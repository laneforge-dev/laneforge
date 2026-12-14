namespace Laneforge.Agents.Abstraction.Parts;

public interface IAgentLaunchHost
{
    Task<AgentLaunchDecision> ReportAsync(AgentLaunchReport report, CancellationToken cancellationToken);
}
