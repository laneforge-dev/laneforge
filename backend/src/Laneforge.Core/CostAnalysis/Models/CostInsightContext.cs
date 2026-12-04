using Laneforge.Core.Abstraction.Pricing;

namespace Laneforge.Core.CostAnalysis.Models;

internal sealed record CostInsightContext(
    IReadOnlyList<CostSessionInput> Sessions,
    IModelPricing Pricing,
    IReadOnlyList<CostLaneOverlap> Overlaps);
