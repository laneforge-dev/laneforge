namespace Laneforge.Core.CostAnalysis.Models;

internal sealed record CostBucket(
    string Key,
    double CostUsd,
    double EstimatedUsd,
    long Tokens,
    int Sessions,
    double? CodexCredits);
