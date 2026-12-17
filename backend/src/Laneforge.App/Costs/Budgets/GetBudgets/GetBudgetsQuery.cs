using Laneforge.Contracts.Costs.Models;
using Mediator;

namespace Laneforge.App.Costs.Budgets.GetBudgets;

public sealed record GetBudgetsQuery(int TimeZoneOffsetMinutes) : IQuery<IReadOnlyList<BudgetStatusContract>>;
