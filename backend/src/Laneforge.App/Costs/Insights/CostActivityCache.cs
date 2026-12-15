using Laneforge.Common.Abstraction.Runtime;
using Laneforge.Common.Runtime;

namespace Laneforge.App.Costs.Insights;

[SingletonService]
internal sealed class CostActivityCache(IRuntimeFactory runtime)
{
    public const int MaximumEntries = 2048;
    public static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(30);

    public IRuntimeCache<SessionActivityKey, SessionCostActivity> Entries { get; } =
        runtime.CreateCache<SessionActivityKey, SessionCostActivity>(new RuntimeCacheOptions("costs.activity")
        {
            Lifetime = Lifetime,
            MaxEntries = MaximumEntries
        });
}
