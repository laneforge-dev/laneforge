using Laneforge.App.Costs.Budgets;

namespace Laneforge.App.Abstraction.Costs;

internal interface IBudgetGuard
{
    void EnsureNewWorkAllowed(double? continuedRunUsd);

    IReadOnlyList<BudgetCrossing> Record(BudgetSpend spend);
}
