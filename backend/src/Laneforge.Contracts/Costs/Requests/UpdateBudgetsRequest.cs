using Laneforge.Contracts.Costs.Models;

namespace Laneforge.Contracts.Costs.Requests;

public sealed record UpdateBudgetsRequest(
    double? DailyUsd,
    BudgetLimitActionContract? DailyAtLimit,
    double? WeeklyUsd,
    BudgetLimitActionContract? WeeklyAtLimit,
    double? MonthlyUsd,
    BudgetLimitActionContract? MonthlyAtLimit,
    double? PerAgentUsd,
    BudgetLimitActionContract? PerAgentAtLimit,
    int? WarnAtPercent);
