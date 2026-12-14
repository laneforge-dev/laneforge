using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Sessions.Mapping;
using Laneforge.App.Sessions.Persistence;
using Laneforge.Contracts.Sessions.Models;
using Mediator;

namespace Laneforge.App.Sessions.GetEvents;

internal sealed class GetSessionEventsHandler(ILaneforgeStore store) : IQueryHandler<GetSessionEventsQuery, IReadOnlyList<AgentEventContract>>
{
    public async ValueTask<IReadOnlyList<AgentEventContract>> Handle(GetSessionEventsQuery query, CancellationToken cancellationToken)
    {
        var session = await store.AgentSessions.GetRequiredAsync(query.SessionId, cancellationToken);
        var rows = query.After is { } after
            ? await store.AgentEvents.ForSessionAsync(session.Id, after, query.Limit, cancellationToken)
            : await store.AgentEvents.LatestForSessionAsync(session.Id, query.Before, query.Limit, cancellationToken);
        var result = new AgentEventContract[rows.Count];
        for (var index = 0; index < rows.Count; index++)
        {
            result[index] = AgentEventMapper.ToContract(rows[index]);
        }

        return result;
    }
}
