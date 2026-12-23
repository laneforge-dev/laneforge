using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using Laneforge.App.Runtime.CacheKeys;
using Laneforge.Common.Abstraction.Runtime;
using Laneforge.Common.Abstraction.Testing;
using Laneforge.Git.Models.Overlaps;

namespace Laneforge.App.Workspaces.Radar;

[SingletonService]
internal sealed class RadarState(IRuntimeCaches caches) : IResettableState
{
    private readonly ConcurrentDictionary<Guid, RadarSnapshot> _snapshots = new();

    public ValueTask ResetAsync(CancellationToken cancellationToken)
    {
        _snapshots.Clear();
        return ValueTask.CompletedTask;
    }

    public RadarSnapshot? Find(Guid repositoryId) => _snapshots.TryGetValue(repositoryId, out var snapshot) ? snapshot : null;

    public bool TryGetChanges(LaneChangesKey key, [MaybeNullWhen(false)] out RadarLaneChanges changes) => caches.TryGet(key, out changes);

    public void SetChanges(LaneChangesKey key, RadarLaneChanges changes) => caches.Set(key, changes);

    public bool TryGetMergeBase(MergeBaseKey pair, [MaybeNullWhen(false)] out string mergeBase)
    {
        if (string.Equals(pair.HeadCommit, pair.BaseCommit, StringComparison.Ordinal))
        {
            mergeBase = pair.HeadCommit;
            return true;
        }

        return caches.TryGet(pair, out mergeBase);
    }

    public void SetMergeBase(MergeBaseKey pair, string mergeBase) => caches.Set(pair, mergeBase);

    public bool TryGetBaseConflicts(BaseConflictsKey key, [MaybeNullWhen(false)] out IReadOnlyList<string> files) => caches.TryGet(key, out files);

    public void SetBaseConflicts(BaseConflictsKey key, IReadOnlyList<string> files) => caches.Set(key, files);

    public bool TryReplace(RadarSnapshot snapshot)
    {
        var current = Find(snapshot.RepositoryId);
        if (RadarSnapshotComparer.Instance.Equals(current, snapshot))
        {
            return false;
        }

        _snapshots[snapshot.RepositoryId] = snapshot;
        return true;
    }

    public void Forget(Guid repositoryId) => _snapshots.TryRemove(repositoryId, out _);
}
