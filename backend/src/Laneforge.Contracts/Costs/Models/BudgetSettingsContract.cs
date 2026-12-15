namespace Laneforge.Contracts.Costs.Models;

public sealed record BudgetSettingsContract(
    double? DailyUsd,
    BudgetLimitActionContract DailyAtLimit,
    double? WeeklyUsd,
    BudgetLimitActionContract WeeklyAtLimit,
    double? MonthlyUsd,
    BudgetLimitActionContract MonthlyAtLimit,
    double? PerAgentUsd,
    BudgetLimitActionContract PerAgentAtLimit,
    int WarnAtPercent);
