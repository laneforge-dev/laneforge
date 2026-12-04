namespace Laneforge.Core.CostAnalysis.Models;

internal sealed record CostSummary(
    double? CodexCredits,
    double TotalUsd,
    double EstimatedUsd,
    long Tokens,
    long CachedInputTokens,
    long UnpricedTokens,
    IReadOnlyList<string> UnpricedModels,
    IReadOnlyList<CostBucket> Hours,
    IReadOnlyList<CostBucket> Days,
    IReadOnlyList<CostBucket> Repositories,
    IReadOnlyList<CostBucket> Lanes,
    IReadOnlyList<CostBucket> Models,
    IReadOnlyList<CostBucket> Sessions);
