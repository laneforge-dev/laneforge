using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Sessions.Persistence;
using Laneforge.App.Sessions.Runtime;
using Laneforge.Contracts.Sessions.Responses;
using Mediator;

namespace Laneforge.App.Sessions.List;

internal sealed class GetSessionsHandler(ILaneforgeStore store, IStoreSqlReader sql, SessionViews views) : IQueryHandler<GetSessionsQuery, GetSessionsResponse>
{
    public async ValueTask<GetSessionsResponse> Handle(GetSessionsQuery query, CancellationToken cancellationToken)
    {
        AgentSessionListCursor? after = AgentSessionListCursor.TryParse(query.After, out var cursor) ? cursor : null;
        var page = await store.AgentSessions.RecentAsync(sql, query.LaneId, query.IncludeArchived, after, query.Take, cancellationToken);
        var sessions = await views.ToContractsAsync(page.Sessions, cancellationToken);
        return new GetSessionsResponse(sessions, page.Next?.Format());
    }
}
