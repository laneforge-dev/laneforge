using Laneforge.App.Costs.Persistence;

namespace Laneforge.App.Costs.Insights;

internal sealed record CostSessionInput(
    CostSessionRow Session,
    IReadOnlyList<CostUsage> Usages,
    IReadOnlyList<CostActivity> Activity,
    string? MainModel,
    double CostUsd,
    double EstimatedUsd);
