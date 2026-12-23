using Laneforge.Common.Abstraction.Runtime;
using Laneforge.Common.Runtime;
using Laneforge.Git.Models.History;

namespace Laneforge.App.Runtime.CacheKeys;

internal readonly record struct LaneHistoryKey(string MergeBase, string HeadCommit) : ICacheKey<IReadOnlyList<GitCommit>>
{
    private static readonly RuntimeCacheOptions CacheOptions = new("lanes.history") { MaxEntries = 256 };

    public RuntimeCacheOptions Options => CacheOptions;
}
