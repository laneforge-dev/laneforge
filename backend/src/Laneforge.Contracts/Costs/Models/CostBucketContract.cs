namespace Laneforge.Contracts.Costs.Models;

public sealed record CostBucketContract(
    string Key,
    string? Label,
    double CostUsd,
    double EstimatedUsd,
    long Tokens,
    int Sessions,
    double? CodexCredits,
    LaneYieldContract? Yield = null,
    bool Removed = false);
