namespace Laneforge.Contracts.Features.Costs.Models;

public sealed record BudgetSettingsContract(
    double? DailyUsd,
    double? WeeklyUsd,
    double? MonthlyUsd,
    double? PerAgentUsd,
    int WarnAtPercent,
    BudgetLimitActionContract AtLimit);
