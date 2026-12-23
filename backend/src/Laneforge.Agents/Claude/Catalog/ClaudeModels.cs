namespace Laneforge.Agents.Claude.Catalog;

[SingletonService]
internal sealed class ClaudeModels : IAgentModels
{
    public Task<AgentModelCatalog> ListAsync(AgentSettings settings, CancellationToken cancellationToken) =>
        Task.FromResult(ClaudeModelCatalog.Catalog);
}
