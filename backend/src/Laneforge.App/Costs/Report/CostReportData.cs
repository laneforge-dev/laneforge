using Laneforge.App.Costs.Persistence;
using Laneforge.App.Costs.Yield;

namespace Laneforge.App.Costs.Report;

internal sealed record CostReportData(
    CostTotalsRow Totals,
    CostTotalsRow Previous,
    IReadOnlyList<string> UnpricedModels,
    IReadOnlyList<CostBucketRow> Days,
    IReadOnlyList<CostBucketRow> Hours,
    IReadOnlyList<CostBucketRow> Repositories,
    IReadOnlyList<CostBucketRow> Lanes,
    IReadOnlyList<CostBucketRow> Models,
    IReadOnlyList<CostSessionRow> Sessions,
    IReadOnlyList<CostLane> CostLanes,
    double? Credits);
