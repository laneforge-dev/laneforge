namespace Laneforge.Agents.Abstraction.Parts;

public interface IAgentLauncher
{
    Task<int> LaunchAsync(AgentLaunchRequest request, IAgentLaunchHost host, CancellationToken cancellationToken);
}
