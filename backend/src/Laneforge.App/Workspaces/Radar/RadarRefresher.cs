using System.Diagnostics;
using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Persistence;
using Laneforge.App.Abstraction.Jobs;
using Laneforge.App.Metrics;
using Laneforge.App.Workspaces.Lanes.Deletions.Persistence;
using Laneforge.App.Workspaces.Lanes.Models;
using Laneforge.App.Workspaces.Lanes.Persistence;
using Laneforge.App.Workspaces.Repositories.Models;
using Laneforge.App.Workspaces.Repositories.Persistence;
using Laneforge.App.Workspaces.Radar.Mapping;
using Laneforge.Contracts.Events;
using Laneforge.Contracts.Workspaces.Models;
using Laneforge.Git.Abstraction;
using Laneforge.Git.Abstraction.Overlaps;
using Laneforge.Git.Exceptions;
using Laneforge.Git.Models.Overlaps;

namespace Laneforge.App.Workspaces.Radar;

internal sealed class RadarRefresher(
    ILaneforgeStore store,
    IUnitOfWorkFactory unitOfWork,
    IGit git,
    IConflictRadar conflictRadar,
    RadarState state,
    RadarSignals signals,
    RadarWatcher watcher,
    TimeProvider time) : IJobService
{
    public async Task RunAsync(CancellationToken cancellationToken)
    {
        var requested = signals.TakePending();
        var repositories = requested.Count > 0 ? requested : await store.Repositories.AllIdsAsync(cancellationToken);
        foreach (var repositoryId in repositories)
        {
            var started = Stopwatch.GetTimestamp();
            try
            {
                await RefreshAsync(repositoryId, cancellationToken);
            }
            catch (GitCommandException exception)
            {
                await PublishFailureAsync(repositoryId, exception.Message, cancellationToken);
            }

            AppMetrics.RadarRefreshDuration.Record(Stopwatch.GetElapsedTime(started).TotalMilliseconds);
        }
    }

    public async Task RefreshAsync(Guid repositoryId, CancellationToken cancellationToken)
    {
        var repository = await store.Repositories.FindAsync(repositoryId, cancellationToken);
        if (repository is null)
        {
            state.Forget(repositoryId);
            watcher.Unwatch(repositoryId);
            return;
        }

        var lanes = await store.Lanes.Active().ForRepositoryAsync(repositoryId, cancellationToken);
        var pending = await store.LaneDeletions.WaitingLaneIdsAsync(repositoryId, cancellationToken);
        var repo = git.In(repository.Path);
        var heads = new RadarHeads(await repo.Branch.ListAsync(cancellationToken));
        var baseCommit = heads.Find(repository.BaseBranch);
        watcher.Sync(repositoryId, WatchedLanes(lanes));
        if (baseCommit is null)
        {
            await PublishAsync(new RadarSnapshot(repositoryId, repository.BaseBranch, "", [], [], $"Base branch '{repository.BaseBranch}' was not found."), cancellationToken);
            return;
        }

        var radarLanes = new List<RadarLane>(lanes.Count);
        var changes = new List<RadarLaneChanges>(lanes.Count);
        foreach (var lane in lanes)
        {
            if (lane.Kind == LaneKind.Output)
            {
                continue;
            }

            var head = lane.Kind == LaneKind.Main ? baseCommit : heads.Find(lane.Branch ?? "");
            if (head is null)
            {
                continue;
            }

            var pair = new RadarCommitPair(head, baseCommit);
            if (!state.TryGetMergeBase(pair, out var mergeBase))
            {
                mergeBase = await repo.MergeBaseAsync(baseCommit, head, cancellationToken) ?? "";
                state.SetMergeBase(pair, mergeBase);
            }

            var key = new LaneChangesKey(lane.Id, head, mergeBase, signals.DirtyStamp(lane.Id));
            if (!state.TryGetChanges(key, out var laneChanges))
            {
                laneChanges = await conflictRadar.ReadLaneAsync(
                    new RadarLaneQuery(lane.Id.ToString("N"), lane.Name, repository.Path, baseCommit, head, lane.WorktreePath),
                    cancellationToken);
                state.SetChanges(key, laneChanges);
            }

            radarLanes.Add(new RadarLane(lane, laneChanges, pending.Contains(lane.Id)));
            changes.Add(laneChanges);
        }

        await PublishAsync(new RadarSnapshot(repositoryId, repository.BaseBranch, baseCommit, radarLanes, conflictRadar.FindOverlaps(changes), null), cancellationToken);
    }

    private async Task PublishFailureAsync(Guid repositoryId, string error, CancellationToken cancellationToken)
    {
        var repository = await store.Repositories.FindAsync(repositoryId, cancellationToken);
        if (repository is not null)
        {
            await PublishAsync(new RadarSnapshot(repositoryId, repository.BaseBranch, "", [], [], error), cancellationToken);
        }
    }

    private async Task PublishAsync(RadarSnapshot snapshot, CancellationToken cancellationToken)
    {
        if (!state.TryReplace(snapshot))
        {
            return;
        }

        await using var work = unitOfWork.Begin();
        foreach (var radarLane in snapshot.Lanes)
        {
            if (string.Equals(radarLane.Lane.LastHeadCommit, radarLane.Changes.HeadCommit, StringComparison.Ordinal))
            {
                continue;
            }

            var lane = await work.Store.Lanes.FirstOrDefaultAsync(row => row.Id == radarLane.Lane.Id, cancellationToken);
            if (lane is null)
            {
                continue;
            }

            lane.LastHeadCommit = radarLane.Changes.HeadCommit;
            radarLane.Lane.LastHeadCommit = radarLane.Changes.HeadCommit;
            work.Store.Lanes.Update(lane);
        }

        work.Events.Publish(new RadarUpdated(snapshot.RepositoryId, RadarMapper.ToContract(snapshot, time.GetUtcNow())));
        await work.CommitAsync(cancellationToken);
    }

    private static IReadOnlyList<WatchedLane> WatchedLanes(IReadOnlyList<LaneRecord> lanes)
    {
        var watched = new List<WatchedLane>(lanes.Count);
        foreach (var lane in lanes)
        {
            if (lane.WorktreePath is { } path && lane.Kind != LaneKind.Output)
            {
                watched.Add(new WatchedLane(lane.RepositoryId, lane.Id, path));
            }
        }

        return watched;
    }
}
