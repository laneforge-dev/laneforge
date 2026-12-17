using Laneforge.App.Costs.Insights;
using Laneforge.Common.Abstraction.Runtime;
using Laneforge.Common.Runtime;

namespace Laneforge.App.Runtime.CacheKeys;

internal readonly record struct SessionCostRecordsKey(Guid SessionId, long LastSequence) : ICacheKey<SessionCostRecords>
{
    private static readonly RuntimeCacheOptions CacheOptions = new("costs.records") { Lifetime = TimeSpan.FromMinutes(30), MaxEntries = 2048 };

    public RuntimeCacheOptions Options => CacheOptions;
}
