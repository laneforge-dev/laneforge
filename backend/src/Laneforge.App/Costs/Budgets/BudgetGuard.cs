using Laneforge.App.Abstraction.Costs;

namespace Laneforge.App.Costs.Budgets;

[SingletonService(typeof(IBudgetGuard))]
internal sealed class BudgetGuard : IBudgetGuard
{
    public void EnsureNewWorkAllowed(double? continuedRunUsd)
    {
    }

    public IReadOnlyList<BudgetCrossing> Record(BudgetSpend spend) => [];
}
