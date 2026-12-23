using Laneforge.Git.Models.Overlaps;
using Laneforge.Common.Abstraction.Runtime;
using Laneforge.Common.Runtime;

namespace Laneforge.App.Runtime.CacheKeys;

internal readonly record struct LaneChangesKey(Guid LaneId, string HeadCommit, string BaseCommit, string MergeBase, long DirtyStamp) : ICacheKey<RadarLaneChanges>
{
    private static readonly RuntimeCacheOptions CacheOptions = new("radar.lane-changes") { Lifetime = TimeSpan.FromMinutes(30) };

    public RuntimeCacheOptions Options => CacheOptions;
}
