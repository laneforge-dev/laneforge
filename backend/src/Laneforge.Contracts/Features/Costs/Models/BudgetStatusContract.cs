namespace Laneforge.Contracts.Features.Costs.Models;

public sealed record BudgetStatusContract(
    BudgetPeriodContract Period,
    double LimitUsd,
    double SpentUsd,
    double ProjectedUsd,
    BudgetStateContract State,
    DateTimeOffset PeriodStart,
    DateTimeOffset PeriodEnd);
