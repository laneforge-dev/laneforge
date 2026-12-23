using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Persistence;
using Laneforge.App.Runtime.LockKeys;
using Laneforge.App.Sessions.Cleanup;
using Laneforge.App.Sessions.Persistence;
using Laneforge.App.Sessions.Runtime;
using Laneforge.App.Workspaces.Lanes;
using Laneforge.App.Workspaces.Lanes.Models;
using Laneforge.App.Workspaces.Radar;
using Laneforge.App.Workspaces.Repositories.Models;
using Laneforge.App.Workspaces.Repositories.Persistence;
using Laneforge.App.Workspaces.Repositories.TaskPrefixes;
using Laneforge.Common.Abstraction.Runtime;
using Laneforge.Contracts.Events;

namespace Laneforge.App.Workspaces.Repositories;

[ScopedService]
internal sealed class RepositoryCleanup(
    IUnitOfWorkFactory unitOfWork,
    LiveSessions liveSessions,
    SessionCleanup sessions,
    IRuntimeLocks locks,
    RadarState radar,
    RadarWatcher watcher,
    TimeProvider time)
{
    public async Task RemoveAsync(RepositoryRecord repository, CancellationToken cancellationToken)
    {
        using var lease = await locks.AcquireAsync(new RepositoryWriteLock(repository.Id), cancellationToken);
        await liveSessions.StopRepositoryAsync(repository.Id, cancellationToken);
        var now = time.GetUtcNow();
        var removedSessions = new List<Guid>();
        await using (var work = unitOfWork.Begin())
        {
            var row = await work.Store.Repositories.GetAsync(repository.Id, cancellationToken);
            row.DeletedAt = now;
            work.Store.Repositories.Update(row);
            foreach (var lane in await work.Store.Lanes.Where(lane => lane.RepositoryId == repository.Id && lane.Status != LaneStatus.Deleted).ToListAsync(cancellationToken))
            {
                lane.Status = LaneStatus.Deleted;
                lane.DeletedAt = now;
                work.Store.Lanes.Update(lane);
            }

            foreach (var session in await work.Store.AgentSessions.Active().Where(session => session.RepositoryId == repository.Id).ToListAsync(cancellationToken))
            {
                await sessions.MarkDeletedAsync(work, session, now, cancellationToken);
                removedSessions.Add(session.Id);
            }

            foreach (var prefix in await work.Store.RepositoryTaskPrefixes.ForRepositoryAsync(repository.Id, cancellationToken))
            {
                work.Store.RetireTaskPrefix(prefix);
            }

            foreach (var deletion in await work.Store.LaneDeletions.Where(deletion => deletion.RepositoryId == repository.Id).ToListAsync(cancellationToken))
            {
                work.Store.LaneDeletions.Remove(deletion);
            }

            work.Events.Add(new LanesChanged());
            work.Events.Publish(new RepositoryRemoved(repository.Id));
            await work.CommitAsync(cancellationToken);
        }

        foreach (var sessionId in removedSessions)
        {
            sessions.RemoveFolders(sessionId);
        }

        radar.Forget(repository.Id);
        watcher.Unwatch(repository.Id);
    }
}
