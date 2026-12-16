using BenchmarkDotNet.Attributes;
using Laneforge.Benchmarks.Baseline.Server;
using Laneforge.Core.Abstraction.Store;
using Laneforge.Core.Store.Models;
using Laneforge.Core.Store.Queries;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.Benchmarks.Baseline.App;

[Scenario("ILaneforgeDatabase.AgentEvents.LatestForSession(take 200).ToListAsync")]
public class StoreReadBenchmarks : BenchmarkBase
{
    private const int EventCount = 10_000;
    private const int ChunkSize = 2_000;
    private const int Take = 200;
    private static readonly DateTimeOffset Now = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private OldHost _host = null!;
    private Guid _sessionId;

    [GlobalSetup]
    public void Setup()
    {
        _host = OldHost.Start();
        var repository = _host.AddRepository(Path.Combine(_host.RootPath, "repo"));
        _sessionId = Guid.NewGuid();
        _host.Commit(database => database.AgentSessions.Add(new AgentSession(
            _sessionId,
            AgentSessionKind.Managed,
            AgentVendor.ClaudeCode,
            repository.Id,
            null,
            "ext-store-read",
            repository.Path,
            null,
            AgentSessionStatus.Running,
            null,
            null,
            Now,
            Now)));
        var large = "{\"kind\":\"toolResult\",\"output\":\"" + new string('x', 20_000) + "\"}";
        const string small = "{\"kind\":\"text\",\"text\":\"A line of the agent answer.\"}";
        for (var first = 1; first <= EventCount; first += ChunkSize)
        {
            var from = first;
            _host.Commit(database =>
            {
                for (var sequence = from; sequence < from + ChunkSize; sequence++)
                {
                    database.AgentEvents.Add(new AgentEventRecord(
                        0,
                        _sessionId,
                        sequence,
                        sequence % 10 == 0 ? "toolResult" : "text",
                        sequence % 10 == 0 ? large : small,
                        Now));
                }
            });
        }
    }

    [GlobalCleanup]
    public void Cleanup() => _host.Dispose();

    [Benchmark]
    public Task<int> LatestForSession() =>
        _host.InScopeAsync(async services =>
        {
            var database = services.GetRequiredService<ILaneforgeDatabase>();
            var events = await database.AgentEvents.LatestForSession(_sessionId, 0, Take).ToListAsync(CancellationToken.None);
            return events.Count;
        });
}
