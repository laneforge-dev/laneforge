using Laneforge.Contracts.Costs.Models;

namespace Laneforge.App.Costs.Budgets;

internal readonly record struct BudgetPeriodBounds(BudgetPeriodContract Period, double LimitUsd, BudgetLimitActionContract AtLimit, DateTimeOffset Start, DateTimeOffset End);
