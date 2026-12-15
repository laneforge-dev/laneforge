using BenchmarkDotNet.Attributes;
using Laneforge.Benchmarks.Baseline.Server;
using Laneforge.Contracts.Features.Costs.Models;
using Laneforge.Core.CostAnalysis.Budgets;
using Laneforge.Host.Features.Costs.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.Benchmarks.Baseline.Costs;

[Scenario("BudgetReportService.ReadAsync (usage events re-read from SQLite on every check)")]
public class BudgetGuardBenchmarks : BenchmarkBase
{
    private OldHost _host = null!;

    [GlobalSetup]
    public void Setup()
    {
        _host = OldHost.Start();
        CostHistorySeeder.Seed(_host, TimeProvider.System.GetUtcNow(), withTools: true);
        _host.InScopeAsync(services => services.GetRequiredService<BudgetSettingsService>().UpdateAsync(
                new BudgetSettings(1_000_000, 1_000_000, 1_000_000, 1_000_000, AtLimit: BudgetLimitAction.BlockNewAgents),
                CancellationToken.None))
            .GetAwaiter()
            .GetResult();
    }

    [GlobalCleanup]
    public void Cleanup() => _host.Dispose();

    [Benchmark]
    public Task<int> EnsureNewWorkAllowed() =>
        _host.InScopeAsync(async services =>
        {
            var statuses = await services.GetRequiredService<BudgetReportService>().ReadAsync(TimeSpan.Zero, CancellationToken.None);
            if (statuses.FirstOrDefault(status => status.State == BudgetStateContract.Over) is { } exceeded)
            {
                throw new InvalidOperationException($"Budget {exceeded.Period} exceeded.");
            }

            return statuses.Length;
        });

    [Benchmark]
    public Task<BudgetStatusContract[]> Current() =>
        _host.InScopeAsync(services => services.GetRequiredService<BudgetReportService>().ReadAsync(TimeSpan.Zero, CancellationToken.None));
}
