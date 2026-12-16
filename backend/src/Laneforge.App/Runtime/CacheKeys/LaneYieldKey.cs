using Laneforge.Common.Abstraction.Runtime;
using Laneforge.Common.Runtime;
using Laneforge.Contracts.Costs.Models;

namespace Laneforge.App.Runtime.CacheKeys;

internal readonly record struct LaneYieldKey(Guid LaneId, string? Head, string BaseHead, string? Fork, bool BranchRemoved) : ICacheKey<LaneYieldContract>
{
    public static RuntimeCacheOptions Options { get; } = new("costs.yield") { MaxEntries = 4096 };
}
