using Laneforge.App.Costs.Budgets;
using Laneforge.App.Costs.Persistence;
using Laneforge.Contracts.Costs.Models;

namespace Laneforge.App.Abstraction.Costs;

internal interface IBudgetGuard
{
    void EnsureNewWorkAllowed(double? continuedRunUsd);
    IReadOnlyList<BudgetStatusContract> Current(TimeSpan utcOffset);
    IReadOnlyList<BudgetCrossing> Record(BudgetSpend spend);
    void Seed(IReadOnlyList<CostLedgerRow> rows);
}
