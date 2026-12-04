namespace Laneforge.Contracts.Features.Costs.Models;

public sealed record CostYieldTotalsContract(
    double ProductiveUsd,
    double RevertedUsd,
    double AbandonedUsd,
    double AmbiguousUsd);
