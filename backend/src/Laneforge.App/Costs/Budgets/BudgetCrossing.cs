using Laneforge.Contracts.Costs.Models;

namespace Laneforge.App.Costs.Budgets;

internal sealed record BudgetCrossing(
    Guid? SessionId,
    Guid? LaneId,
    BudgetPeriodContract? Period,
    double LimitUsd,
    double SpentUsd,
    BudgetStateContract State,
    BudgetLimitActionContract AtLimit,
    bool Crossed);
