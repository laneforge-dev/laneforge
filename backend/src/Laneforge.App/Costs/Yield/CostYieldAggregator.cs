using Laneforge.App.Costs.Insights;
using Laneforge.Contracts.Costs.Models;

namespace Laneforge.App.Costs.Yield;

internal static class CostYieldAggregator
{
    public static CostYieldSummary Summarize(IReadOnlyList<CostSessionInput> inputs, IReadOnlyDictionary<Guid, LaneYieldContract> laneYields)
    {
        Dictionary<LaneYieldContract, double> totals = [];
        Dictionary<Guid, LaneYieldContract> sessions = [];
        foreach (var input in inputs)
        {
            if (input.Usages.Count == 0)
            {
                continue;
            }

            var yield = laneYields.GetValueOrDefault(input.Session.LaneId, LaneYieldContract.Ambiguous);
            totals[yield] = totals.GetValueOrDefault(yield) + input.CostUsd;
            sessions[input.Session.SessionId] = yield;
        }

        return new CostYieldSummary(totals, sessions);
    }
}
