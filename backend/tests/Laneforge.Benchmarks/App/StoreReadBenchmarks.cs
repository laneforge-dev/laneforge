using BenchmarkDotNet.Attributes;
using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Sessions.Models;
using Laneforge.App.Sessions.Persistence;
using Laneforge.Contracts.Sessions.Models;
using Laneforge.Testing.Agents;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.Benchmarks.App;

[Scenario(
    "Store read",
    "AgentEventQueries.LatestForSessionAsync and NextEventSequenceAsync on ILaneforgeStore (old: StoreQueries.LatestForSession on ILaneforgeDatabase)",
    91,
    "69/91-z2-performance",
    "one session with 10,000 events, every 10th event a 20 KB tool result; the latest 200 events, and the next sequence number")]
public class StoreReadBenchmarks : BenchmarkBase
{
    private const int EventCount = 10_000;
    private const int ChunkSize = 2_000;
    private const int Take = 200;
    private static readonly DateTimeOffset Now = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private SessionBenchmarkWorld _world = null!;
    private Guid _sessionId;

    [GlobalSetup]
    public void Setup()
    {
        _world = SessionBenchmarkWorld.Create(FakeAgent.Exclusive());
        _sessionId = _world.AddSession(AgentSessionKindContract.Managed, "ext-store-read").Id;
        var large = "{\"kind\":\"toolResult\",\"output\":\"" + new string('x', 20_000) + "\"}";
        const string small = "{\"kind\":\"text\",\"text\":\"A line of the agent answer.\"}";
        for (var first = 1; first <= EventCount; first += ChunkSize)
        {
            var from = first;
            _world.CommitAsync(work =>
            {
                for (var sequence = from; sequence < from + ChunkSize; sequence++)
                {
                    work.Store.AgentEvents.Add(new AgentEventRecord
                    {
                        SessionId = _sessionId,
                        Sequence = sequence,
                        Kind = sequence % 10 == 0 ? "toolResult" : "text",
                        Payload = sequence % 10 == 0 ? large : small,
                        CreatedAt = Now
                    });
                }
            }).GetAwaiter().GetResult();
        }
    }

    [GlobalCleanup]
    public void Cleanup() => _world.Dispose();

    [Benchmark]
    public async Task<int> LatestForSession()
    {
        await using var scope = _world.Harness.Services.CreateAsyncScope();
        var store = scope.ServiceProvider.GetRequiredService<ILaneforgeStore>();
        var events = await store.AgentEvents.LatestForSessionAsync(_sessionId, null, Take, CancellationToken.None);
        return events.Count;
    }

    [Benchmark]
    [NewInIssue(91)]
    public async Task<long> NextSequence()
    {
        await using var scope = _world.Harness.Services.CreateAsyncScope();
        var store = scope.ServiceProvider.GetRequiredService<ILaneforgeStore>();
        return await store.NextEventSequenceAsync(_sessionId, CancellationToken.None);
    }
}
