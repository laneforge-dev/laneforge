using Laneforge.Contracts.Features.Costs.Models;

namespace Laneforge.Contracts.Features.Costs.Endpoints.UpdateBudgets;

public sealed record UpdateBudgetsRequest(
    double? DailyUsd,
    double? WeeklyUsd,
    double? MonthlyUsd,
    double? PerAgentUsd,
    int? WarnAtPercent = null,
    BudgetLimitActionContract? AtLimit = null);
