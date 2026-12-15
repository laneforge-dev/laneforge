using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Media.Mapping;
using Laneforge.App.Sessions.Persistence;
using Laneforge.Contracts.Media.Models;
using Laneforge.Contracts.Media.Responses;
using Mediator;

namespace Laneforge.App.Media.List;

internal sealed class GetAgentMediaHandler(ILaneforgeStore store, SessionMediaRegistry registry)
    : IQueryHandler<GetAgentMediaQuery, GetAgentMediaResponse>
{
    public async ValueTask<GetAgentMediaResponse> Handle(GetAgentMediaQuery query, CancellationToken cancellationToken)
    {
        await store.AgentSessions.GetRequiredAsync(query.SessionId, cancellationToken);
        MediaSourceNames.TryParse(query.Sources, out var sources);
        var page = await registry.ListAsync(
            store,
            query.SessionId,
            new MediaQuery(query.Kind, sources, query.Search, query.Before, query.Around, query.Limit ?? GetAgentMediaQuery.DefaultLimit),
            cancellationToken);
        var items = new AgentMediaContract[page.Items.Count];
        for (var index = 0; index < items.Length; index++)
        {
            items[index] = MediaMapper.ToContract(page.Items[index]);
        }

        return new GetAgentMediaResponse(items, page.NextCursor, page.Total);
    }
}
