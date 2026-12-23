namespace Laneforge.Agents.Abstraction.Parts;

public interface IAgentModels
{
    Task<AgentModelCatalog> ListAsync(AgentSettings settings, CancellationToken cancellationToken);
}
