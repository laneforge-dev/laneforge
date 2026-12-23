using Laneforge.Agents.Abstraction;
using Laneforge.App.Mappers;
using Laneforge.Contracts.AgentCatalog.Models;
using Laneforge.Contracts.AgentCatalog.Responses;
using Mediator;

namespace Laneforge.App.AgentCatalog.RefreshModels;

internal sealed class RefreshAgentModelsHandler(IAgentFactory agents, AgentModelCatalogs catalogs)
    : ICommandHandler<RefreshAgentModelsCommand, GetAgentModelsResponse>
{
    public async ValueTask<GetAgentModelsResponse> Handle(RefreshAgentModelsCommand command, CancellationToken cancellationToken)
    {
        var all = agents.All;
        var reads = await Task.WhenAll(all.Select(agent => catalogs.RefreshAsync(agent, cancellationToken)));
        var entries = new AgentModelsContract[all.Count];
        var failed = new List<string>();
        for (var index = 0; index < all.Count; index++)
        {
            var id = all[index].Descriptor.Id.Value;
            entries[index] = Mapper.Map(id, reads[index].Catalog);
            if (reads[index].Failed)
            {
                failed.Add(id);
            }
        }

        return new GetAgentModelsResponse(entries, failed);
    }
}
