using Laneforge.App.Costs.Budgets.GetBudgets;
using Laneforge.App.Costs.Budgets.Models;
using Laneforge.App.IntegrationTests.Costs.Support;
using Laneforge.App.IntegrationTests.Sessions.Support;
using Laneforge.App.IntegrationTests.Support;
using Laneforge.App.Persistence;
using Laneforge.Contracts.Costs.Models;
using Laneforge.Testing.Hosting;
using Laneforge.Testing.Store;

namespace Laneforge.App.IntegrationTests.Costs;

public sealed class BudgetGuardStartupTests
{
    [Fact]
    public async Task Startup_seeds_the_guard_from_stored_costs()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var store = await TestStore.CreateAsync(cancellationToken);
        await using (var first = AppHarness.Create().WithStore(store).Build())
        {
            await first.InitializeAsync();
            var repository = Seed.Repository();
            repository.DeletedAt = Seed.Now;
            var lane = Seed.Lane(repository.Id);
            var session = Seed.Session(repository.Id, lane.Id);
            await first.CommitAsync(work =>
            {
                work.Store.Repositories.Add(repository);
                work.Store.Lanes.Add(lane);
                work.Store.AgentSessions.Add(session);
                work.Store.CostRecords.Add(Cost(session, 1, Seed.Now, 1.5));
                work.Store.CostRecords.Add(Cost(session, 2, Seed.Now.AddHours(2), 2.5));
                work.Store.CostRecords.Add(Cost(session, 3, Seed.Now.AddDays(-3), 7));
            });
        }

        await using var second = AppHarness.Create().WithStore(store).Build();
        await second.InitializeAsync();
        await second.UseBudgetsAsync(new BudgetSettings { DailyUsd = 10, MonthlyUsd = 100 });

        var statuses = await second.QueryAsync(new GetBudgetsQuery(0));

        var dayStart = Seed.Now;
        var sqlDay = (await second.LoadAsync((store, token) => store.CostRecords.Where(record => record.OccurredAt >= dayStart).ToListAsync(token))).Sum(record => record.CostUsd ?? 0);
        statuses.Single(status => status.Period == BudgetPeriodContract.Day).SpentUsd.Should().Be(sqlDay).And.Be(4);
        statuses.Single(status => status.Period == BudgetPeriodContract.Month).SpentUsd.Should().Be(4);
    }

    private static Laneforge.App.Costs.Models.CostRecord Cost(Laneforge.App.Sessions.Models.AgentSessionRecord session, long sequence, DateTimeOffset at, double cost)
    {
        var record = Seed.Cost(session, sequence);
        record.OccurredAt = at;
        record.CostUsd = cost;
        return record;
    }
}
