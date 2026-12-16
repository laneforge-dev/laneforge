using System.Diagnostics;
using Laneforge.App.Abstraction.Jobs;
using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Mappers;
using Laneforge.App.Metrics;
using Laneforge.App.Persistence;
using Laneforge.App.Runtime.CacheKeys;
using Laneforge.App.Workspaces.Lanes.Deletions.Persistence;
using Laneforge.App.Workspaces.Lanes.Models;
using Laneforge.App.Workspaces.Lanes.Persistence;
using Laneforge.App.Workspaces.Repositories.Models;
using Laneforge.App.Workspaces.Repositories.Persistence;
using Laneforge.Contracts.Events;
using Laneforge.Contracts.Workspaces.Models;
using Laneforge.Git.Abstraction;
using Laneforge.Git.Abstraction.Overlaps;
using Laneforge.Git.Models.History;
using Laneforge.Git.Models.Overlaps;

namespace Laneforge.App.Workspaces.Radar;

internal sealed partial class RadarRefresher(
    ILaneforgeStore store,
    IUnitOfWorkFactory unitOfWork,
    IGit git,
    IConflictRadar conflictRadar,
    RadarState state,
    RadarSignals signals,
    RadarWatcher watcher,
    TimeProvider time,
    ILogger<RadarRefresher> logger) : IJobService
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
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                LogRefreshFailed(repositoryId, exception);
                await PublishFailureAsync(repositoryId, Mapper.MapText(exception), cancellationToken);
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
            await PublishAsync(new RadarSnapshot(repositoryId, repository.BaseBranch, "", [], [], BaseBranchNotFound(repository.BaseBranch)), cancellationToken);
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

            var pair = new MergeBaseKey(head, baseCommit);
            if (!state.TryGetMergeBase(pair, out var mergeBase))
            {
                mergeBase = await repo.MergeBaseAsync(baseCommit, head, cancellationToken) ?? "";
                state.SetMergeBase(pair, mergeBase);
            }

            var key = new LaneChangesKey(lane.Id, head, mergeBase, signals.DirtyStamp(lane.Id));
            DisplayText? error = null;
            if (!state.TryGetChanges(key, out var laneChanges))
            {
                var query = new RadarLaneQuery(lane.Id.ToString("N"), lane.Name, repository.Path, baseCommit, head, lane.WorktreePath);
                try
                {
                    laneChanges = await conflictRadar.ReadLaneAsync(query, cancellationToken);
                    state.SetChanges(key, laneChanges);
                }
                catch (LaneforgeException exception)
                {
                    laneChanges = Unreadable(query, mergeBase);
                    error = Mapper.MapText(exception);
                }
            }

            radarLanes.Add(new RadarLane(lane, laneChanges, pending.Contains(lane.Id), error));
            changes.Add(laneChanges);
        }

        await PublishAsync(new RadarSnapshot(repositoryId, repository.BaseBranch, baseCommit, radarLanes, conflictRadar.FindOverlaps(changes), null), cancellationToken);
    }

    private async Task PublishFailureAsync(Guid repositoryId, DisplayText error, CancellationToken cancellationToken)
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

            var laneId = radarLane.Lane.Id;
            await work.Store.Lanes.Where(row => row.Id == laneId).ExecuteUpdateAsync(row => row.LastHeadCommit, radarLane.Changes.HeadCommit, cancellationToken);
            radarLane.Lane.LastHeadCommit = radarLane.Changes.HeadCommit;
        }

        work.Events.Publish(new RadarUpdated(snapshot.RepositoryId, Mapper.Map(snapshot, time.GetUtcNow())));
        await work.CommitAsync(cancellationToken);
    }

    private static DisplayText BaseBranchNotFound(string branch) =>
        new(TextCodes.RadarBaseBranchNotFound, $"Base branch '{branch}' was not found.", new ErrorValues { { "branch", branch } });

    private static RadarLaneChanges Unreadable(RadarLaneQuery query, string mergeBase) =>
        new(query.Key, query.DisplayName, query.HeadCommit, mergeBase, default, false, [], new Dictionary<string, GitFileDiff>());

    [LoggerMessage(Level = LogLevel.Warning, Message = "Refreshing the radar of repository {RepositoryId} failed")]
    private partial void LogRefreshFailed(Guid repositoryId, Exception exception);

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
