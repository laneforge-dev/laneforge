using BenchmarkDotNet.Attributes;
using Laneforge.App.Persistence.Connections;
using Laneforge.App.Sessions.Models;
using Laneforge.Testing.Fakes;
using Laneforge.Testing.Files;
using Laneforge.Testing.Store;
using Microsoft.Extensions.Options;

namespace Laneforge.Benchmarks.App;

[Scenario("Store commit", "LaneforgeConnection.BeginImmediate + Table<AgentEventRecord>.Add + Commit", 93, "69/93-f5-app-server-foundation", "agent event rows committed in one transaction on a migrated WAL database with the app's connection settings")]
public class StoreCommitBenchmarks : BenchmarkBase
{
    private static readonly Guid SessionId = Guid.Parse("0193e0a0-0000-7000-8000-000000000010");
    private static readonly DateTimeOffset Now = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private TestStore _store = null!;
    private LaneforgeConnection _connection = null!;
    private long _sequence;

    [Params(1, 64)]
    public int Inserts { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        _store = TestStore.CreateAsync(CancellationToken.None).GetAwaiter().GetResult();
        var connections = new LaneforgeConnectionFactory(new FakeLaneforgeDirectories(_store.DataRoot), Options.Create(new StoreOptions()));
        _connection = connections.Open();
        _connection.Execute("PRAGMA foreign_keys = OFF;");
    }

    [GlobalCleanup]
    public void Cleanup()
    {
        _connection.Dispose();
        TestDirectory.Delete(_store.DataRoot);
    }

    [Benchmark]
    public void CommitAgentEvents()
    {
        using var transaction = _connection.BeginImmediate();
        var table = _connection.Table<AgentEventRecord>();
        for (var i = 0; i < Inserts; i++)
        {
            table.Add(new AgentEventRecord
            {
                SessionId = SessionId,
                Sequence = ++_sequence,
                Kind = "message",
                Payload = "{\"type\":\"message\",\"text\":\"hello\"}",
                CreatedAt = Now
            });
        }

        transaction.Commit();
    }
}
