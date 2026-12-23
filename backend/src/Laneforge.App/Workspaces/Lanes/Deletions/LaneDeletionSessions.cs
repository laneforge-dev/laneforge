using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Persistence;
using Laneforge.App.Sessions.Persistence;
using Laneforge.App.Sessions.Runtime;
using Laneforge.Contracts.Events;

namespace Laneforge.App.Workspaces.Lanes.Deletions;

[ScopedService]
internal sealed class LaneDeletionSessions(SessionViews views)
{
    public async Task MarkAsync(IUnitOfWork work, Guid laneId, Guid? deletionId, CancellationToken cancellationToken)
    {
        var laneSessions = deletionId is null
            ? await work.Store.AgentSessions.ForLane(laneId).Where(session => session.LaneDeletionId != null).ToListAsync(cancellationToken)
            : await work.Store.AgentSessions.ForLane(laneId).ToListAsync(cancellationToken);
        foreach (var session in laneSessions)
        {
            session.LaneDeletionId = deletionId;
            session.Revision++;
            work.Store.AgentSessions.Update(session);
            work.Events.Publish(new AgentSessionChanged(session.Id, await views.ToContractAsync(session, cancellationToken)));
        }
    }
}
