using Laneforge.App.Abstraction.Costs;
using Laneforge.Contracts.Costs.Models;
using Mediator;

namespace Laneforge.App.Costs.Budgets.GetBudgets;

internal sealed class GetBudgetsHandler(IBudgetGuard guard) : IQueryHandler<GetBudgetsQuery, IReadOnlyList<BudgetStatusContract>>
{
    public ValueTask<IReadOnlyList<BudgetStatusContract>> Handle(GetBudgetsQuery query, CancellationToken cancellationToken) =>
        ValueTask.FromResult(guard.Current(TimeSpan.FromMinutes(query.TimeZoneOffsetMinutes)));
}
