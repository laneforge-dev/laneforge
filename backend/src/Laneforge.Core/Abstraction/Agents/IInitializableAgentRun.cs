namespace Laneforge.Core.Abstraction.Agents;

internal interface IInitializableAgentRun
{
    Task InitializeAsync(AgentStartRequest request, CancellationToken cancellationToken);
}
