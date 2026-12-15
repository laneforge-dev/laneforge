using Laneforge.Contracts.Costs.Models;
using Mediator;

namespace Laneforge.App.Costs.Budgets.UpdateBudgets;

public sealed record UpdateBudgetsCommand(
    double? DailyUsd,
    BudgetLimitActionContract? DailyAtLimit,
    double? WeeklyUsd,
    BudgetLimitActionContract? WeeklyAtLimit,
    double? MonthlyUsd,
    BudgetLimitActionContract? MonthlyAtLimit,
    double? PerAgentUsd,
    BudgetLimitActionContract? PerAgentAtLimit,
    int? WarnAtPercent) : ICommand<BudgetSettingsContract>;
