using BenchmarkDotNet.Attributes;
using Laneforge.Agents.Models.Events;
using Laneforge.App.Costs.Insights;
using Laneforge.App.Costs.Report;
using Laneforge.App.Costs.Yield;
using Laneforge.App.Persistence;
using Laneforge.App.Runtime.CacheKeys;
using Laneforge.App.Sessions.Persistence;
using Laneforge.Benchmarks.App;
using Laneforge.Common.Abstraction.Runtime;
using Laneforge.Contracts.Sessions.Models;
using Laneforge.Testing.Agents;
using Laneforge.Testing.Builders;
using Mediator;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.Benchmarks.Costs;

[Scenario(
    "Cost report",
    "GetCostReportHandler (via IMediator)",
    88,
    "69/88-k-costs-budgets",
    "50 managed sessions with the 50,000 usage events and 25,000 tool calls (2 KB results) of `costs/cost-history.tsv`, report over the default 30-day range")]
public class CostReportBenchmarks : BenchmarkBase
{
    private SessionBenchmarkWorld _world = null!;

    [GlobalSetup]
    public void Setup()
    {
        _world = SessionBenchmarkWorld.Create(FakeAgent.Exclusive());
        var now = _world.Harness.Time.GetUtcNow();
        foreach (var session in CostHistoryRow.ReadAll().GroupBy(row => row.Session))
        {
            var record = _world.AddSession(AgentSessionKindContract.Managed, $"ext-{session.Key}");
            _world.CommitAsync(work =>
            {
                long sequence = 0;
                var tool = 0;
                foreach (var row in session)
                {
                    var at = now.AddMinutes(-row.MinutesAgo);
                    var usage = new UsageReported(CostBuilders.AUsage(row.Model, row.Input, row.CacheRead, 0, row.Output, at: at), new AgentCost(row.CostUsd, null, AgentCostSource.Reported));
                    work.Store.AgentEvents.Append(record.Id, ++sequence, usage, at);
                    work.Store.CostRecords.Add(CostBuilders.ACostRecord(record.Id, row.CostUsd, row.Model, row.Input, row.CacheRead, output: row.Output, sequence: sequence, at: at, repositoryId: _world.RepositoryId, laneId: _world.LaneId, agentId: _world.Agent.Descriptor.Id.Value));
                    if (row.Tool)
                    {
                        var id = $"t{tool++}";
                        work.Store.AgentEvents.Append(record.Id, ++sequence, new ToolStarted(new AgentToolCall(id, "Bash", AgentToolCategory.Command, "{\"command\":\"dotnet test\"}", null)), at);
                        work.Store.AgentEvents.Append(record.Id, ++sequence, new ToolFinished(id, new string('x', 2000), row.ToolError, null, []), at);
                    }
                }
            }).GetAwaiter().GetResult();
        }
    }

    [GlobalCleanup]
    public void Cleanup() => _world.Dispose();

    [Benchmark]
    public async Task<double> ColdCache()
    {
        var caches = _world.Harness.Services.GetRequiredService<IRuntimeCaches>();
        caches.Clear<SessionActivityKey>();
        caches.Clear<LaneYieldKey>();
        return await ReportAsync();
    }

    [Benchmark]
    public Task<double> WarmCache() => ReportAsync();

    private async Task<double> ReportAsync()
    {
        await using var scope = _world.Harness.Services.CreateAsyncScope();
        var report = await scope.ServiceProvider.GetRequiredService<IMediator>().Send(new GetCostReportQuery(null, null, 0, null, null), CancellationToken.None);
        return report.TotalUsd;
    }
}
