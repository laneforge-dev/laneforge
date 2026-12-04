using Laneforge.Core.CostAnalysis.Models;

namespace Laneforge.Core.CostAnalysis;

internal static class CostYieldAggregator
{
    public static CostYieldSummary Summarize(
        IReadOnlyList<CostSessionInput> inputs,
        CostLaneLookup lanes,
        IReadOnlyDictionary<string, CostYieldKind> laneYields)
    {
        Dictionary<CostYieldKind, double> totals = [];
        Dictionary<Guid, CostYieldKind> sessions = [];
        foreach (var input in inputs)
        {
            foreach (var record in input.Records)
            {
                var lane = lanes.Resolve(input.Session, record);
                var yield = laneYields.GetValueOrDefault(lane.Key, CostYieldKind.Ambiguous);
                totals[yield] = totals.GetValueOrDefault(yield) + (record.CostUsd ?? 0);
                sessions[input.Session.Id] = sessions.TryGetValue(input.Session.Id, out var previous) && previous != yield
                    ? CostYieldKind.Mixed
                    : yield;
            }
        }

        return new CostYieldSummary(totals, sessions);
    }
}
