using Laneforge.App.Costs.Yield;
using Laneforge.Contracts.Costs.Models;

namespace Laneforge.App.Mappers;

internal static partial class Mapper
{
    public static CostYieldTotalsContract Map(CostYieldSummary yield) =>
        new(
            yield.Totals.GetValueOrDefault(LaneYieldContract.Productive),
            yield.Totals.GetValueOrDefault(LaneYieldContract.Reverted),
            yield.Totals.GetValueOrDefault(LaneYieldContract.Abandoned),
            yield.Totals.GetValueOrDefault(LaneYieldContract.Ambiguous));
}
