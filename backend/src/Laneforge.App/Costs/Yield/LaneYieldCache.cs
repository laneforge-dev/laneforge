using Laneforge.Common.Abstraction.Runtime;
using Laneforge.Common.Runtime;
using Laneforge.Contracts.Costs.Models;

namespace Laneforge.App.Costs.Yield;

[SingletonService]
internal sealed class LaneYieldCache(IRuntimeFactory runtime)
{
    public const int MaximumEntries = 4096;

    public IRuntimeCache<LaneYieldKey, LaneYieldContract> Entries { get; } =
        runtime.CreateCache<LaneYieldKey, LaneYieldContract>(new RuntimeCacheOptions("costs.yield") { MaxEntries = MaximumEntries });
}
