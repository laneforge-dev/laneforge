using Laneforge.App.Abstraction.Costs;
using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Abstraction.Startup;
using Laneforge.App.Costs.Persistence;
using Laneforge.App.Persistence;

namespace Laneforge.App.Costs.Budgets;

internal sealed class BudgetLedgerLoader(IServiceScopeFactory scopes, IBudgetGuard guard, TimeProvider timeProvider) : IAppStateLoader
{
    public async Task LoadAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        var reader = scope.ServiceProvider.GetRequiredService<IStoreSqlReader>();
        StoreParameter[] parameters = [new("@from", timeProvider.GetUtcNow().AddDays(-BudgetLedger.RetainedDays))];
        guard.Seed(await reader.QueryAsync(CostReportSql.Ledger, parameters, CostLedgerRow.Read, cancellationToken));
    }
}
