using Laneforge.App.Costs.Insights;
using Laneforge.Common.Abstraction.Runtime;
using Laneforge.Common.Runtime;

namespace Laneforge.App.Runtime.CacheKeys;

internal readonly record struct SessionActivityKey(Guid SessionId, long LastSequence) : ICacheKey<SessionCostActivity>
{
    private static readonly RuntimeCacheOptions CacheOptions = new("costs.activity") { Lifetime = TimeSpan.FromMinutes(30), MaxEntries = 2048 };

    public RuntimeCacheOptions Options => CacheOptions;
}
