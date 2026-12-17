using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Persistence;
using Laneforge.App.Runtime.LockKeys;
using Laneforge.App.Workspaces.Lanes.Deletions.Persistence;
using Laneforge.App.Workspaces.Lanes.Deletions.Exceptions;
using Laneforge.App.Workspaces.Lanes.Exceptions;
using Laneforge.App.Workspaces.Lanes.Persistence;
using Laneforge.App.Workspaces.Radar;
using Laneforge.Common.Abstraction.Runtime;
using Laneforge.Contracts.Workspaces.Models;
using Mediator;

namespace Laneforge.App.Workspaces.Lanes.Deletions.Cancel;

internal sealed class CancelLaneDeletionHandler(
    ILaneforgeStore store,
    IUnitOfWorkFactory unitOfWork,
    LaneDeletionSessions sessions,
    IRuntimeLocks locks,
    RadarSignals radar) : ICommandHandler<CancelLaneDeletionCommand>
{
    public async ValueTask<Unit> Handle(CancelLaneDeletionCommand command, CancellationToken cancellationToken)
    {
        var lane = await store.Lanes.GetAsync(command.LaneId, cancellationToken);
        if (lane.RepositoryId != command.RepositoryId)
        {
            throw new LaneNotFoundException(command.LaneId);
        }

        using (await locks.AcquireAsync(new LaneDeletionLock(lane.Id), cancellationToken))
        await using (var work = unitOfWork.Begin())
        {
            var deletion = await work.Store.LaneDeletions.ForLaneAsync(lane.Id, cancellationToken)
                           ?? throw new LaneDeletionNotFoundException(lane.Id);
            if (deletion.Status != LaneDeletionStatus.Waiting)
            {
                throw new LaneDeletionNotCancellableException(lane.Id);
            }

            await sessions.MarkAsync(work, lane.Id, null, cancellationToken);
            work.Store.LaneDeletions.Remove(deletion);
            await work.CommitAsync(cancellationToken);
        }

        radar.Request(lane.RepositoryId);
        return Unit.Value;
    }
}
