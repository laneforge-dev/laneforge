using System.Text.Json;
using BenchmarkDotNet.Attributes;
using Laneforge.Agents.Models.Events;
using Laneforge.App.Abstraction.Costs;
using Laneforge.App.Costs.Insights;
using Laneforge.App.Costs.Report;
using Laneforge.App.Costs.Yield;
using Laneforge.App.Persistence;
using Laneforge.App.Sessions.Persistence;
using Laneforge.Benchmarks.App;
using Laneforge.Contracts.Sessions.Models;
using Laneforge.Testing.Agents;
using Laneforge.Testing.Builders;
using Mediator;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.Benchmarks.Costs;

public class CostReportBenchmarks : BenchmarkBase
{
    private const int Sessions = 50;
    private const int UsagePerSession = 1000;
    private const int ToolCallsPerSession = 500;

    private SessionBenchmarkWorld _world = null!;
    private DateTimeOffset _now;

    [GlobalSetup]
    public void Setup()
    {
        _world = SessionBenchmarkWorld.Create(FakeAgent.Exclusive());
        _now = _world.Harness.Time.GetUtcNow();
        for (var sessionIndex = 0; sessionIndex < Sessions; sessionIndex++)
        {
            var session = _world.AddSession(AgentSessionKindContract.Managed, $"ext-{sessionIndex}");
            _world.CommitAsync(work =>
            {
                long sequence = 0;
                for (var index = 0; index < UsagePerSession; index++)
                {
                    var at = _now.AddMinutes(-(index * 40 + sessionIndex));
                    var usage = new UsageReported(CostBuilders.AUsage(index % 3 == 0 ? "claude-opus-4-6" : "claude-sonnet-4-6", 2000 + index, 30_000, 0, 400, at: at), new AgentCost(0.05, null, AgentCostSource.Reported));
                    work.Store.AgentEvents.Append(session.Id, ++sequence, usage, at);
                    var record = CostBuilders.ACostRecord(session.Id, 0.05, usage.Usage.Model, usage.Usage.InputTokens, 30_000, output: 400, sequence: sequence, at: at, repositoryId: _world.RepositoryId, laneId: _world.LaneId, agentId: _world.Agent.Descriptor.Id.Value);
                    work.Store.CostRecords.Add(record);
                    if (index < ToolCallsPerSession)
                    {
                        var id = $"t{index}";
                        work.Store.AgentEvents.Append(session.Id, ++sequence, new ToolStarted(new AgentToolCall(id, "Bash", AgentToolCategory.Command, "{\"command\":\"dotnet test\"}", null)), at);
                        work.Store.AgentEvents.Append(session.Id, ++sequence, new ToolFinished(id, new string('x', 2000), index % 7 == 0, null, []), at);
                    }
                }
            }).GetAwaiter().GetResult();
        }
    }

    [GlobalCleanup]
    public void Cleanup() => _world.Dispose();

    [Benchmark(Baseline = true)]
    public async Task<double> OldPathPayloadScan()
    {
        await using var scope = _world.Harness.Services.CreateAsyncScope();
        var store = scope.ServiceProvider.GetRequiredService<Laneforge.App.Abstraction.Persistence.ILaneforgeStore>();
        var pricing = scope.ServiceProvider.GetRequiredService<IModelPricing>();
        var from = _now.AddDays(-60);
        var rows = await store.AgentEvents.Where(row => row.CreatedAt >= from).ToListAsync(CancellationToken.None);
        var total = 0.0;
        foreach (var row in rows)
        {
            if (JsonSerializer.Deserialize(row.Payload, AgentEventJsonContext.Default.AgentEvent) is UsageReported usage)
            {
                total += pricing.Estimate(usage.Usage) ?? 0;
                total += pricing.Estimate(usage.Usage) ?? 0;
            }
        }

        return total;
    }

    [Benchmark]
    public async Task<double> ColdCache()
    {
        _world.Harness.Services.GetRequiredService<CostActivityCache>().Entries.Clear();
        _world.Harness.Services.GetRequiredService<LaneYieldCache>().Entries.Clear();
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
