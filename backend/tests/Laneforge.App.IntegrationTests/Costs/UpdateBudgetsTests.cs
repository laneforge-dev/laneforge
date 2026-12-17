using Laneforge.App.Costs.Budgets;
using Laneforge.App.Costs.Budgets.GetBudgets;
using Laneforge.App.Costs.Budgets.UpdateBudgets;
using Laneforge.App.IntegrationTests.Costs.Support;
using Laneforge.App.IntegrationTests.Sessions.Support;
using Laneforge.Common.Abstraction.Paths;
using Laneforge.Contracts.Costs.Models;
using Laneforge.Testing.Hosting;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.App.IntegrationTests.Costs;

public sealed class UpdateBudgetsTests : IAsyncLifetime
{
    private readonly AppHarness _harness = AppHarness.Create().Build();

    public ValueTask InitializeAsync() => _harness.InitializeAsync();

    public ValueTask DisposeAsync() => _harness.DisposeAsync();

    private string BudgetsFile => Path.Combine(_harness.Services.GetRequiredService<ILaneforgeDirectories>().Settings, "budgets.json");

    [Fact]
    public async Task Update_writes_the_budgets_file()
    {
        var saved = await _harness.SendAsync(Update(5, BudgetLimitActionContract.Warn));

        saved.DailyUsd.Should().Be(5);
        saved.DailyAtLimit.Should().Be(BudgetLimitActionContract.Warn);
        var json = await File.ReadAllTextAsync(BudgetsFile, TestContext.Current.CancellationToken);
        json.Should().Contain("\"dailyUsd\": 5").And.Contain("\"dailyAtLimit\": \"warn\"");
    }

    [Fact]
    public async Task Unchanged_update_writes_nothing()
    {
        await _harness.SendAsync(Update(5, BudgetLimitActionContract.Warn));
        File.Delete(BudgetsFile);

        await _harness.SendAsync(Update(5, BudgetLimitActionContract.Warn));

        File.Exists(BudgetsFile).Should().BeFalse();
    }

    [Fact]
    public async Task Budgets_reflect_new_limits_without_restart()
    {
        await _harness.SendAsync(Update(5, BudgetLimitActionContract.Block));

        var statuses = await _harness.QueryAsync(new GetBudgetsQuery(0));

        statuses.Should().ContainSingle().Which.LimitUsd.Should().Be(5);
    }

    [Fact]
    public async Task Lowering_a_limit_below_spend_blocks_immediately()
    {
        _harness.Spend(3);
        await _harness.SendAsync(Update(10, BudgetLimitActionContract.Block));
        _harness.Budgets().EnsureNewWorkAllowed(null);

        await _harness.SendAsync(Update(2, BudgetLimitActionContract.Block));

        _harness.Budgets().Invoking(guard => guard.EnsureNewWorkAllowed(null)).Should().Throw<BudgetExceededException>();
    }

    private static UpdateBudgetsCommand Update(double daily, BudgetLimitActionContract action) =>
        new(daily, action, null, BudgetLimitActionContract.Block, null, BudgetLimitActionContract.Block, null, BudgetLimitActionContract.Stop, 80);
}
