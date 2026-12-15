using BenchmarkDotNet.Attributes;
using Laneforge.Benchmarks.Baseline.Server;
using Laneforge.Host.Features.Costs.Endpoints.GetCosts;
using Mediator;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.Benchmarks.Baseline.Costs;

[Scenario("GetCostsQueryHandler (via IMediator) -> CostReportService.BuildAsync, no cache")]
public class CostReportBenchmarks : BenchmarkBase
{
    private OldHost _host = null!;

    [GlobalSetup]
    public void Setup()
    {
        _host = OldHost.Start();
        CostHistorySeeder.Seed(_host, TimeProvider.System.GetUtcNow(), withTools: true);
    }

    [GlobalCleanup]
    public void Cleanup() => _host.Dispose();

    [Benchmark]
    public Task<double> ColdCache() => ReportAsync();

    [Benchmark]
    public Task<double> WarmCache() => ReportAsync();

    private Task<double> ReportAsync() =>
        _host.InScopeAsync(async services =>
        {
            var report = await services.GetRequiredService<IMediator>().Send(new GetCostsQuery(null, null, 0, null), CancellationToken.None);
            return report.TotalUsd;
        });
}
