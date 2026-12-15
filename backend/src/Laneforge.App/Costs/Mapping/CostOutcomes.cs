using Laneforge.Contracts.Costs.Models;

namespace Laneforge.App.Costs.Mapping;

internal static class CostOutcomes
{
    public static CostSessionOutcomeContract From(LaneYieldContract? yield) => yield switch
    {
        LaneYieldContract.Productive => CostSessionOutcomeContract.Merged,
        LaneYieldContract.Abandoned or LaneYieldContract.Reverted => CostSessionOutcomeContract.Abandoned,
        _ => CostSessionOutcomeContract.Open
    };
}
