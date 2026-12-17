using Laneforge.Agents.Abstraction;
using Laneforge.App.Abstraction.AgentCatalog;
using Laneforge.App.Mappers;
using Laneforge.Contracts.AgentCatalog.Models;
using Laneforge.Contracts.AgentCatalog.Responses;
using Laneforge.Git.Abstraction;
using Laneforge.Git.Abstraction.GitHub;
using Mediator;

namespace Laneforge.App.AgentCatalog.Get;

internal sealed class GetAgentCatalogHandler(IAgentFactory agents, IAgentAvailability availability, IGit git, IGitHub gitHub)
    : IQueryHandler<GetAgentCatalogQuery, GetAgentCatalogResponse>
{
    public async ValueTask<GetAgentCatalogResponse> Handle(GetAgentCatalogQuery query, CancellationToken cancellationToken)
    {
        var entries = Task.WhenAll(agents.All.Select(agent => EntryAsync(agent, cancellationToken)));
        var gitInstallation = git.InspectAsync(cancellationToken);
        var gitHubInstallation = gitHub.InspectAsync(cancellationToken);
        await Task.WhenAll(entries, gitInstallation, gitHubInstallation);
        return new GetAgentCatalogResponse(
            await entries,
            new AgentToolsContract(Mapper.Map(await gitInstallation), Mapper.Map(await gitHubInstallation)));
    }

    private async Task<AgentCatalogEntryContract> EntryAsync(IAgent agent, CancellationToken cancellationToken) =>
        Mapper.Map(agent.Descriptor, await availability.GetAsync(agent.Descriptor.Id, cancellationToken));
}
