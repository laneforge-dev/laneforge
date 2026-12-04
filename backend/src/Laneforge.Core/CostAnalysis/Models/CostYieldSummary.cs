namespace Laneforge.Core.CostAnalysis.Models;

internal sealed record CostYieldSummary(
    IReadOnlyDictionary<CostYieldKind, double> Totals,
    IReadOnlyDictionary<Guid, CostYieldKind> Sessions);
