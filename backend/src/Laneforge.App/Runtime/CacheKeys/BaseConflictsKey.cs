using Laneforge.Common.Abstraction.Runtime;
using Laneforge.Common.Runtime;

namespace Laneforge.App.Runtime.CacheKeys;

internal readonly record struct BaseConflictsKey(string HeadCommit, string BaseCommit) : ICacheKey<IReadOnlyList<string>>
{
    private static readonly RuntimeCacheOptions CacheOptions = new("radar.base-conflicts") { MaxEntries = 4096 };

    public RuntimeCacheOptions Options => CacheOptions;
}
