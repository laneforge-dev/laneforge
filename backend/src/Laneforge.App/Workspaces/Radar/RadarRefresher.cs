using System.Diagnostics;
using Laneforge.App.Abstraction.Jobs;
using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Mappers;
using Laneforge.App.Metrics;
using Laneforge.App.Persistence;
using Laneforge.App.Runtime.CacheKeys;
using Laneforge.App.Runtime.LockKeys;
using Laneforge.App.Workspaces.Lanes.Deletions.Persistence;
using Laneforge.App.Workspaces.Lanes.Models;
using Laneforge.App.Workspaces.Lanes.Persistence;
using Laneforge.App.Workspaces.Repositories.Models;
using Laneforge.App.Workspaces.Repositories.Persistence;
using Laneforge.Common.Abstraction.Runtime;
using Laneforge.Contracts.Events;
using Laneforge.Contracts.Workspaces.Models;
using Laneforge.Git.Abstraction;
using Laneforge.Git.Abstraction.Overlaps;
using Laneforge.Git.Abstraction.Repositories;
using Laneforge.Git.Models.History;
using Laneforge.Git.Models.Overlaps;
using Laneforge.Git.Models.Status;

namespace Laneforge.App.Workspaces.Radar;

internal sealed partial class RadarRefresher(
    ILaneforgeStore store,
    IUnitOfWorkFactory unitOfWork,
    IGit git,
    IConflictRadar conflictRadar,
    RadarState state,
    RadarSignals signals,
    RadarWatcher watcher,
    RadarReadSlots slots,
    IRuntimeLocks locks,
    IOptions<RadarOptions> options,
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
            await RefreshAsync(repositoryId, cancellationToken);
            AppMetrics.RadarRefreshDuration.Record(Stopwatch.GetElapsedTime(started).TotalMilliseconds);
        }
    }

    public async Task<RadarSnapshot?> LoadAsync(Guid repositoryId, CancellationToken cancellationToken)
    {
        if (state.Find(repositoryId) is { } known)
        {
            return known;
        }

        using var lease = await locks.AcquireAsync(new RadarRefreshLock(repositoryId), cancellationToken);
        if (state.Find(repositoryId) is { } refreshed)
        {
            return refreshed;
        }

        await RefreshLockedOrReportAsync(repositoryId, cancellationToken);
        return state.Find(repositoryId);
    }

    public async Task RefreshAsync(Guid repositoryId, CancellationToken cancellationToken)
    {
        using var lease = await locks.AcquireAsync(new RadarRefreshLock(repositoryId), cancellationToken);
        await RefreshLockedOrReportAsync(repositoryId, cancellationToken);
    }

    private async Task RefreshLockedOrReportAsync(Guid repositoryId, CancellationToken cancellationToken)
    {
        try
        {
            await RefreshLockedAsync(repositoryId, cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            LogRefreshFailed(repositoryId, exception);
            await PublishFailureAsync(repositoryId, Mapper.MapText(exception), cancellationToken);
        }
    }

    private async Task RefreshLockedAsync(Guid repositoryId, CancellationToken cancellationToken)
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
        var heads = new RadarHeads(await slots.RunAsync(repo.Branch.ListAsync, cancellationToken));
        var baseCommit = heads.Find(repository.BaseBranch);
        await watcher.SyncAsync(repositoryId, WatchedLanes(lanes), cancellationToken);
        if (baseCommit is null)
        {
            await PublishAsync(new RadarSnapshot(repositoryId, repository.BaseBranch, "", [], [], BaseBranchNotFound(repository.BaseBranch)), cancellationToken);
            return;
        }

        var targets = Targets(lanes, heads, baseCommit);
        var reads = new RadarLaneRead[targets.Count];
        List<int>? misses = null;
        for (var index = 0; index < targets.Count; index++)
        {
            if (TryReadCached(targets[index], out reads[index]))
            {
                continue;
            }

            (misses ??= []).Add(index);
        }

        if (misses is not null)
        {
            await Parallel.ForEachAsync(
                misses,
                new ParallelOptions { MaxDegreeOfParallelism = options.Value.ReadParallelism, CancellationToken = cancellationToken },
                async (index, token) => reads[index] = await slots.RunAsync(slotToken => ReadLaneAsync(repo, repository.Path, targets[index], slotToken), token));
        }

        var conflicts = await BaseConflictsAsync(repository.Path, targets, reads, cancellationToken);
        var radarLanes = new List<RadarLane>(targets.Count);
        var changes = new List<RadarLaneChanges>(targets.Count);
        for (var index = 0; index < targets.Count; index++)
        {
            var target = targets[index];
            var lane = target.Lane;
            radarLanes.Add(new RadarLane(lane, reads[index].Changes, pending.Contains(lane.Id), reads[index].Error ?? target.BaseError, target.BaseCommit, conflicts[index]));
            changes.Add(reads[index].Changes);
        }

        await PublishAsync(new RadarSnapshot(repositoryId, repository.BaseBranch, baseCommit, radarLanes, conflictRadar.FindOverlaps(changes), null), cancellationToken);
    }

    private static List<RadarTarget> Targets(IReadOnlyList<LaneRecord> lanes, RadarHeads heads, string baseCommit)
    {
        var targets = new List<RadarTarget>(lanes.Count);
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

            if (lane.Kind == LaneKind.Main || lane.BaseBranch is not { } laneBase)
            {
                targets.Add(new RadarTarget(lane, head, baseCommit, null));
                continue;
            }

            var laneBaseCommit = heads.Find(laneBase);
            targets.Add(laneBaseCommit is null
                ? new RadarTarget(lane, head, baseCommit, BaseBranchNotFound(laneBase))
                : new RadarTarget(lane, head, laneBaseCommit, null));
        }

        return targets;
    }

    private bool TryReadCached(RadarTarget target, out RadarLaneRead read)
    {
        if (state.TryGetMergeBase(new MergeBaseKey(target.Head, target.BaseCommit), out var mergeBase)
            && state.TryGetChanges(KeyOf(target, mergeBase), out var changes)
            && IsSettled(changes))
        {
            read = new RadarLaneRead(changes, null);
            return true;
        }

        read = default;
        return false;
    }

    private async Task<RadarLaneRead> ReadLaneAsync(IGitRepository repo, string repositoryPath, RadarTarget target, CancellationToken cancellationToken)
    {
        var baseCommit = target.BaseCommit;
        var pair = new MergeBaseKey(target.Head, baseCommit);
        if (!state.TryGetMergeBase(pair, out var mergeBase))
        {
            mergeBase = await repo.MergeBaseAsync(baseCommit, target.Head, cancellationToken) ?? "";
            state.SetMergeBase(pair, mergeBase);
        }

        var key = KeyOf(target, mergeBase);
        if (state.TryGetChanges(key, out var cached) && IsSettled(cached))
        {
            return new RadarLaneRead(cached, null);
        }

        var lane = target.Lane;
        var query = new RadarLaneQuery(lane.Id.ToString("N"), lane.Name, repositoryPath, baseCommit, target.Head, lane.WorktreePath)
        {
            MergeBase = new RadarMergeBase(mergeBase.Length == 0 ? null : mergeBase)
        };
        try
        {
            var changes = await conflictRadar.ReadLaneAsync(query, cancellationToken);
            state.SetChanges(key, changes);
            return new RadarLaneRead(changes, null);
        }
        catch (LaneforgeException exception)
        {
            return new RadarLaneRead(Unreadable(query, mergeBase), Mapper.MapText(exception));
        }
    }

    private async Task<IReadOnlyList<string>[]> BaseConflictsAsync(string repositoryPath, List<RadarTarget> targets, RadarLaneRead[] reads, CancellationToken cancellationToken)
    {
        var conflicts = new IReadOnlyList<string>[targets.Count];
        List<int>? misses = null;
        for (var index = 0; index < targets.Count; index++)
        {
            conflicts[index] = [];
            if (!MayConflictWithBase(targets[index], reads[index]))
            {
                continue;
            }

            if (state.TryGetBaseConflicts(BaseConflictsKeyOf(targets[index]), out var cached))
            {
                conflicts[index] = cached;
                continue;
            }

            (misses ??= []).Add(index);
        }

        if (misses is not null)
        {
            await Parallel.ForEachAsync(
                misses,
                new ParallelOptions { MaxDegreeOfParallelism = options.Value.ReadParallelism, CancellationToken = cancellationToken },
                async (index, token) => conflicts[index] = await slots.RunAsync(slotToken => ReadBaseConflictsAsync(repositoryPath, targets[index], slotToken), token));
        }

        return conflicts;
    }

    private async Task<IReadOnlyList<string>> ReadBaseConflictsAsync(string repositoryPath, RadarTarget target, CancellationToken cancellationToken)
    {
        try
        {
            var files = await conflictRadar.ReadBaseConflictsAsync(repositoryPath, target.BaseCommit, target.Head, cancellationToken);
            state.SetBaseConflicts(BaseConflictsKeyOf(target), files);
            return files;
        }
        catch (LaneforgeException exception)
        {
            LogBaseConflictsFailed(target.Lane.Id, exception);
            return [];
        }
    }

    private static bool MayConflictWithBase(RadarTarget target, RadarLaneRead read) =>
        target.Lane.Kind == LaneKind.Branch
        && target.BaseError is null
        && read.Error is null
        && read.Changes.Operation == GitOperationKind.None
        && read.Changes.Divergence.Behind > 0
        && !string.Equals(target.Head, target.BaseCommit, StringComparison.Ordinal);

    private static BaseConflictsKey BaseConflictsKeyOf(RadarTarget target) => new(target.Head, target.BaseCommit);

    private static bool IsSettled(RadarLaneChanges changes) => changes.Operation == GitOperationKind.None && changes.ConflictCount == 0;

    private LaneChangesKey KeyOf(RadarTarget target, string mergeBase) =>
        new(target.Lane.Id, target.Head, target.BaseCommit, mergeBase, signals.DirtyStamp(target.Lane.Id));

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

    [LoggerMessage(Level = LogLevel.Warning, Message = "Checking lane {LaneId} for conflicts with its base branch failed")]
    private partial void LogBaseConflictsFailed(Guid laneId, Exception exception);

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
