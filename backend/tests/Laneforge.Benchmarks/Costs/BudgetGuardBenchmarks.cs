using BenchmarkDotNet.Attributes;
using Laneforge.App.Costs.Budgets;
using Laneforge.App.Costs.Budgets.Models;
using Laneforge.App.Costs.Persistence;
using Laneforge.Contracts.Costs.Models;
using Laneforge.Testing.Fakes;

namespace Laneforge.Benchmarks.Costs;

[Scenario(
    "Budget guard",
    "BudgetGuard (in-memory ledger)",
    88,
    "69/88-k-costs-budgets",
    "daily, weekly, monthly and per-agent limits over the 50,000 usage rows of `costs/cost-history.tsv` (about 28 days of spend)")]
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
        var buckets = new Dictionary<long, double>();
        foreach (var row in CostHistoryRow.ReadAll())
        {
            var bucket = BudgetLedger.BucketOf(now.AddMinutes(-row.MinutesAgo));
            buckets[bucket] = buckets.GetValueOrDefault(bucket) + row.CostUsd;
        }

        _guard.Seed([.. buckets.Select(pair => new CostLedgerRow { Bucket = pair.Key, CostUsd = pair.Value })]);
        _spend = new BudgetSpend(Guid.NewGuid(), Guid.NewGuid(), 1, 1.01, now, 0.01);
    }

    [Benchmark]
    public void EnsureNewWorkAllowed() => _guard.EnsureNewWorkAllowed(10);

    [Benchmark]
    public IReadOnlyList<BudgetStatusContract> Current() => _guard.Current(TimeSpan.Zero);

    [Benchmark]
    [NewInIssue(88)]
    public int Record() => _guard.Record(_spend).Count;
}
