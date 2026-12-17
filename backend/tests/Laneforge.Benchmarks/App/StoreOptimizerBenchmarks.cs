using BenchmarkDotNet.Attributes;
using Laneforge.App.Persistence.Maintenance;
using Laneforge.App.Sessions.Models;
using Laneforge.Contracts.Sessions.Models;
using Laneforge.Testing.Agents;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.Benchmarks.App;

[NewInIssue(91)]
[Scenario(
    "Store optimizer",
    "StoreOptimizer.RunAsync: PRAGMA analysis_limit = 400; PRAGMA optimize = 0x10002 on a pooled connection",
    91,
    "69/91-z2-performance",
    "a store with one session and 50,000 events; the first run analyzes, later runs find nothing to do")]
public class StoreOptimizerBenchmarks : BenchmarkBase
{
    private const int EventCount = 50_000;
    private const int ChunkSize = 5_000;
    private static readonly DateTimeOffset Now = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private SessionBenchmarkWorld _world = null!;

    [GlobalSetup]
    public void Setup()
    {
        _world = SessionBenchmarkWorld.Create(FakeAgent.Exclusive());
        var sessionId = _world.AddSession(AgentSessionKindContract.Managed, "ext-optimize").Id;
        for (var first = 1; first <= EventCount; first += ChunkSize)
        {
            var from = first;
            _world.CommitAsync(work =>
            {
                for (var sequence = from; sequence < from + ChunkSize; sequence++)
                {
                    work.Store.AgentEvents.Add(new AgentEventRecord
                    {
                        SessionId = sessionId,
                        Sequence = sequence,
                        Kind = "text",
                        Payload = "{\"kind\":\"text\",\"text\":\"A line of the agent answer.\"}",
                        CreatedAt = Now
                    });
                }
            }).GetAwaiter().GetResult();
        }
    }

    [GlobalCleanup]
    public void Cleanup() => _world.Dispose();

    [Benchmark]
    public async Task Optimize()
    {
        await using var scope = _world.Harness.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<StoreOptimizer>().RunAsync(CancellationToken.None);
    }
}
