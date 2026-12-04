namespace Laneforge.Core.CostAnalysis.Budgets;

internal sealed record BudgetStatus(
    BudgetPeriod Period,
    double LimitUsd,
    double SpentUsd,
    double ProjectedUsd,
    BudgetState State,
    DateTimeOffset PeriodStart,
    DateTimeOffset PeriodEnd);
