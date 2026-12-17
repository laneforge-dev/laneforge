using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Persistence;
using Laneforge.App.Sessions.Cleanup;
using Laneforge.App.Sessions.Persistence;
using Laneforge.App.Workspaces.Lanes.Models;
using Laneforge.App.Workspaces.Lanes.Persistence;
using Laneforge.App.Workspaces.Radar;
using Laneforge.App.Workspaces.Repositories.Models;
using Laneforge.App.Workspaces.Repositories.Persistence;
using Laneforge.Common.Abstraction.Paths;
using Laneforge.Contracts.Workspaces.Models;
using Laneforge.Git.Abstraction;
using Laneforge.Git.Abstraction.Repositories;

namespace Laneforge.App.Workspaces.Lanes.Deletions;

[ScopedService]
internal sealed class LaneCleanup(
    ILaneforgeStore store,
    IUnitOfWorkFactory unitOfWork,
    IGit git,
    IPathRules paths,
    SessionCleanup sessions,
    RadarSignals radar,
    RadarWatcher watcher,
    TimeProvider time)
{
    public async Task FinishAsync(LaneDeletionRecord deletion, CancellationToken cancellationToken)
    {
        var lane = await store.Lanes.GetAsync(deletion.LaneId, cancellationToken);
        var repository = await store.Repositories.GetAsync(lane.RepositoryId, cancellationToken);
        var laneSessions = await store.AgentSessions.ForLane(lane.Id).ToListAsync(cancellationToken);

        foreach (var session in laneSessions)
        {
            await sessions.StopAsync(session, cancellationToken);
        }

        if (deletion.RemoveAgentFiles)
        {
            foreach (var session in laneSessions)
            {
                var known = await store.ObservedCursors.PathsForAsync(session.Id, cancellationToken);
                var files = await sessions.FindFilesAsync(session, known, cancellationToken);
                await sessions.DeleteFilesAsync(session, files, includeLeftovers: true, cancellationToken);
            }
        }

        if (deletion.RemoveWorktree && lane.Kind == LaneKind.Branch)
        {
            watcher.Suspend(lane.Id);
            await RemoveWorktreeAsync(git.In(repository.Path), repository, lane, cancellationToken);
        }

        await using (var work = unitOfWork.Begin())
        {
            foreach (var session in laneSessions)
            {
                if (await work.Store.AgentSessions.FindActiveAsync(session.Id, cancellationToken) is { } row)
                {
                    await sessions.MarkDeletedAsync(work, row, time.GetUtcNow(), cancellationToken);
                }
            }

            var laneRow = await work.Store.Lanes.GetAsync(lane.Id, cancellationToken);
            laneRow.Status = LaneStatus.Deleted;
            laneRow.DeletedAt = time.GetUtcNow();
            work.Store.Lanes.Update(laneRow);
            work.Events.Add(new LanesChanged());
            if (await work.Store.LaneDeletions.FirstOrDefaultAsync(row => row.Id == deletion.Id, cancellationToken) is { } deletionRow)
            {
                work.Store.LaneDeletions.Remove(deletionRow);
            }

            await work.CommitAsync(cancellationToken);
        }

        foreach (var session in laneSessions)
        {
            sessions.RemoveFolders(session.Id);
        }

        watcher.Forget(lane.Id);
        radar.Request(repository.Id);
    }

    private async Task RemoveWorktreeAsync(IGitRepository repo, RepositoryRecord repository, LaneRecord lane, CancellationToken cancellationToken)
    {
        if (lane.WorktreePath is { } worktreePath)
        {
            foreach (var worktree in await repo.Worktree.ListAsync(cancellationToken))
            {
                if (paths.AreSame(worktree.Path, worktreePath))
                {
                    await repo.Worktree.RemoveAsync(worktree.Path, force: true, cancellationToken);
                    break;
                }
            }
        }

        if (lane.Branch is { } branch
            && !string.Equals(branch, repository.BaseBranch, StringComparison.Ordinal)
            && await repo.Branch.HeadAsync(branch, cancellationToken) is not null)
        {
            await repo.Branch.DeleteAsync(branch, force: true, cancellationToken);
        }
    }
}
