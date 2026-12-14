namespace Laneforge.App.Costs.Budgets;

internal sealed record BudgetSpend(Guid SessionId, Guid LaneId, double RunTotalBeforeUsd, double RunTotalAfterUsd, DateTimeOffset OccurredAt, double CostUsd);
