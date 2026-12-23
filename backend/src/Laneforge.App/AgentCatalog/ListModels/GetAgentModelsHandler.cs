using Laneforge.Agents.Abstraction;
using Laneforge.App.Mappers;
using Laneforge.Contracts.AgentCatalog.Models;
using Laneforge.Contracts.AgentCatalog.Responses;
using Mediator;

namespace Laneforge.App.AgentCatalog.ListModels;

internal sealed class GetAgentModelsHandler(IAgentFactory agents, AgentModelCatalogs catalogs)
    : IQueryHandler<GetAgentModelsQuery, GetAgentModelsResponse>
{
    public async ValueTask<GetAgentModelsResponse> Handle(GetAgentModelsQuery query, CancellationToken cancellationToken) =>
        new(await Task.WhenAll(agents.All.Select(agent => EntryAsync(agent, cancellationToken))), []);

    private async Task<AgentModelsContract> EntryAsync(IAgent agent, CancellationToken cancellationToken) =>
        Mapper.Map(agent.Descriptor.Id.Value, (await catalogs.GetAsync(agent, cancellationToken)).Catalog);
}
