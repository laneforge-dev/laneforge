namespace Laneforge.Contracts.Costs.Models;

public sealed record BudgetStatusContract(
    BudgetPeriodContract Period,
    double LimitUsd,
    BudgetLimitActionContract AtLimit,
    double SpentUsd,
    double ProjectedUsd,
    BudgetStateContract State,
    DateTimeOffset PeriodStart,
    DateTimeOffset PeriodEnd);
