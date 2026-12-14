using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Persistence;
using Laneforge.App.Sessions.Persistence;
using Laneforge.App.Sessions.Runtime;
using Laneforge.Contracts.Sessions.Models;
using Mediator;

namespace Laneforge.App.Sessions.List;

internal sealed class GetSessionsHandler(ILaneforgeStore store, SessionViews views) : IQueryHandler<GetSessionsQuery, IReadOnlyList<AgentSessionContract>>
{
    public async ValueTask<IReadOnlyList<AgentSessionContract>> Handle(GetSessionsQuery query, CancellationToken cancellationToken)
    {
        var sessions = query.LaneId is { } laneId ? store.AgentSessions.ForLane(laneId) : store.AgentSessions.Active();
        var rows = await sessions.OrderByDescending(session => session.UpdatedAt).ToListAsync(cancellationToken);
        return await views.ToContractsAsync(rows, cancellationToken);
    }
}
