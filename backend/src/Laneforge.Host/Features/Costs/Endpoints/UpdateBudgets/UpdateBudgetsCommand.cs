using Laneforge.Contracts.Features.Costs.Models;

namespace Laneforge.Host.Features.Costs.Endpoints.UpdateBudgets;

internal sealed record UpdateBudgetsCommand(
    double? DailyUsd,
    double? WeeklyUsd,
    double? MonthlyUsd,
    double? PerAgentUsd,
    int? WarnAtPercent,
    BudgetLimitActionContract? AtLimit) : ICommand<BudgetSettingsContract>;
