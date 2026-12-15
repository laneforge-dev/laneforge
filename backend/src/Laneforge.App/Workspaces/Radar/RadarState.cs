using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using Laneforge.Common.Abstraction.Runtime;
using Laneforge.Common.Runtime;
using Laneforge.Git.Models.Overlaps;

namespace Laneforge.App.Workspaces.Radar;

[SingletonService]
internal sealed class RadarState(IRuntimeFactory runtime)
{
    private readonly ConcurrentDictionary<Guid, RadarSnapshot> _snapshots = new();

    private readonly IRuntimeCache<LaneChangesKey, RadarLaneChanges> _laneChanges =
        runtime.CreateCache<LaneChangesKey, RadarLaneChanges>(new RuntimeCacheOptions("radar.lane-changes") { Lifetime = TimeSpan.FromMinutes(30) });

    private readonly IRuntimeCache<RadarCommitPair, string> _mergeBases =
        runtime.CreateCache<RadarCommitPair, string>(new RuntimeCacheOptions("radar.merge-bases") { MaxEntries = 4096 });

    public RadarSnapshot? Find(Guid repositoryId) => _snapshots.TryGetValue(repositoryId, out var snapshot) ? snapshot : null;

    public bool TryGetChanges(LaneChangesKey key, [MaybeNullWhen(false)] out RadarLaneChanges changes) => _laneChanges.TryGet(key, out changes);

    public void SetChanges(LaneChangesKey key, RadarLaneChanges changes) => _laneChanges.Set(key, changes);

    public bool TryGetMergeBase(RadarCommitPair pair, [MaybeNullWhen(false)] out string mergeBase) => _mergeBases.TryGet(pair, out mergeBase);

    public void SetMergeBase(RadarCommitPair pair, string mergeBase) => _mergeBases.Set(pair, mergeBase);

    public bool TryReplace(RadarSnapshot snapshot)
    {
        var current = Find(snapshot.RepositoryId);
        if (current is not null && RadarSnapshotEquality.Same(current, snapshot))
        {
            return false;
        }

        _snapshots[snapshot.RepositoryId] = snapshot;
        return true;
    }

    public void Forget(Guid repositoryId) => _snapshots.TryRemove(repositoryId, out _);
}
