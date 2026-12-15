using BenchmarkDotNet.Attributes;
using Laneforge.App.Costs.Budgets;
using Laneforge.App.Costs.Budgets.Models;
using Laneforge.App.Costs.Persistence;
using Laneforge.Contracts.Costs.Models;
using Laneforge.Testing.Fakes;

namespace Laneforge.Benchmarks.Costs;

public class BudgetGuardBenchmarks : BenchmarkBase
{
    private BudgetGuard _guard = null!;
    private BudgetSpend _spend = null!;

    [GlobalSetup]
    public void Setup()
    {
        var settings = new BudgetSettings { DailyUsd = 1_000_000, WeeklyUsd = 1_000_000, MonthlyUsd = 1_000_000, PerAgentUsd = 1_000_000 };
        _guard = new BudgetGuard(new InMemorySettings<BudgetSettings>(settings), TimeProvider.System);
        var now = TimeProvider.System.GetUtcNow();
        var rows = new List<CostLedgerRow>(BudgetLedger.Capacity);
        for (var index = 0; index < BudgetLedger.Capacity; index++)
        {
            rows.Add(new CostLedgerRow { Bucket = BudgetLedger.BucketOf(now.AddSeconds(-index * BudgetLedger.BucketSeconds)), CostUsd = 0.25 });
        }

        _guard.Seed(rows);
        _spend = new BudgetSpend(Guid.NewGuid(), Guid.NewGuid(), 1, 1.01, now, 0.01);
    }

    [Benchmark]
    public void EnsureNewWorkAllowed() => _guard.EnsureNewWorkAllowed(10);

    [Benchmark]
    public IReadOnlyList<BudgetStatusContract> Current() => _guard.Current(TimeSpan.FromHours(2));

    [Benchmark]
    public int Record() => _guard.Record(_spend).Count;
}
