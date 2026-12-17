using Laneforge.Contracts.Costs.Models;

namespace Laneforge.App.Mappers;

internal static partial class Mapper
{
    public static CostSessionOutcomeContract Map(LaneYieldContract? yield) => yield switch
    {
        LaneYieldContract.Productive => CostSessionOutcomeContract.Merged,
        LaneYieldContract.Abandoned or LaneYieldContract.Reverted => CostSessionOutcomeContract.Abandoned,
        _ => CostSessionOutcomeContract.Open
    };
}
