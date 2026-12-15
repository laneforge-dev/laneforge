using BenchmarkDotNet.Attributes;
using Laneforge.Core.Events;
using Laneforge.Core.Store.Models;
using Laneforge.Core.Store.Options;
using Laneforge.Core.Store.Sqlite;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Laneforge.Benchmarks.Baseline.App;

[Scenario("LaneforgeDatabase.AgentEvents.Add + SaveChangesAsync (one scoped database per commit)")]
public class StoreCommitBenchmarks : BenchmarkBase
{
    private static readonly Guid SessionId = Guid.Parse("0193e0a0-0000-7000-8000-000000000010");
    private static readonly DateTimeOffset Now = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private readonly IServiceProvider _services = new ServiceCollection().BuildServiceProvider();
    private string _root = "";
    private LaneforgeConnectionPool _pool = null!;

    [Params(1, 64)]
    public int Inserts { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        _root = Path.Combine(Path.GetTempPath(), "laneforge-bench", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_root);
        _pool = new LaneforgeConnectionPool(new LaneforgeDatabaseOptions(Options.Create(new StoreOptions { DatabasePath = Path.Combine(_root, "laneforge.db") })));
        new DatabaseInitializer(_pool).Initialize();
        using var database = NewDatabase();
        database.AgentSessions.Add(new AgentSession(
            SessionId,
            AgentSessionKind.Managed,
            AgentVendor.ClaudeCode,
            null,
            null,
            null,
            "/tmp/cwd",
            null,
            AgentSessionStatus.Running,
            null,
            null,
            Now,
            Now));
        database.SaveChangesAsync(CancellationToken.None).GetAwaiter().GetResult();
    }

    [GlobalCleanup]
    public void Cleanup()
    {
        _pool.Dispose();
        Directory.Delete(_root, recursive: true);
    }

    [Benchmark]
    public async Task CommitAgentEvents()
    {
        using var database = NewDatabase();
        for (var i = 0; i < Inserts; i++)
        {
            database.AgentEvents.Add(new AgentEventRecord(0, SessionId, 0, "message", "{\"type\":\"message\",\"text\":\"hello\"}", Now));
        }

        await database.SaveChangesAsync(CancellationToken.None);
    }

    private LaneforgeDatabase NewDatabase() =>
        new(_pool, new EventCollection(), new EventDispatcher(_services, NullLogger<EventDispatcher>.Instance));
}
