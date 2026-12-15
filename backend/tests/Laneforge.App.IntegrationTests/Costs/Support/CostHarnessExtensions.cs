using Laneforge.App.Abstraction.Costs;
using Laneforge.App.Costs.Budgets;
using Laneforge.App.Costs.Budgets.Models;
using Laneforge.Common.Abstraction.Settings;
using Laneforge.Testing.Hosting;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.App.IntegrationTests.Costs.Support;

internal static class CostHarnessExtensions
{
    public static Task UseBudgetsAsync(this AppHarness harness, BudgetSettings settings) =>
        harness.Services.GetRequiredService<ISettings<BudgetSettings>>().SaveAsync(settings, TestContext.Current.CancellationToken);

    public static IBudgetGuard Budgets(this AppHarness harness) => harness.Services.GetRequiredService<IBudgetGuard>();

    public static void Spend(this AppHarness harness, double costUsd) =>
        harness.Budgets().Record(new BudgetSpend(Guid.NewGuid(), Guid.NewGuid(), 0, 0, harness.Time.GetUtcNow(), costUsd));
}
