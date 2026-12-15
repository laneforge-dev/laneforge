using Laneforge.App.Abstraction.Costs;

namespace Laneforge.App.Costs.Insights;

internal sealed record CostInsightContext(IReadOnlyList<CostSessionInput> Sessions, IModelPricing Pricing, IReadOnlyList<CostLaneOverlap> Overlaps);
