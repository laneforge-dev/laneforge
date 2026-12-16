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
    private TestStore _plainStore = null!;
    private LaneforgeConnection _connection = null!;
    private LaneforgeConnection _plainConnection = null!;
    private long _sequence;

    [Params(1, 64)]
    public int Inserts { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        _store = TestStore.CreateAsync(CancellationToken.None).GetAwaiter().GetResult();
        _connection = Open(_store);
        _plainStore = TestStore.CreateAsync(CancellationToken.None).GetAwaiter().GetResult();
        _plainConnection = Open(_plainStore);
        RebuildWithoutAutoincrement(_plainConnection);
    }

    [GlobalCleanup]
    public void Cleanup()
    {
        _connection.Dispose();
        _plainConnection.Dispose();
        TestDirectory.Delete(_store.DataRoot);
        TestDirectory.Delete(_plainStore.DataRoot);
    }

    [Benchmark]
    public void CommitAgentEvents() => Commit(_connection);

    [Benchmark]
    [NewInIssue(91)]
    public void CommitAgentEventsWithoutAutoincrement() => Commit(_plainConnection);

    private static LaneforgeConnection Open(TestStore store)
    {
        var connections = new LaneforgeConnectionFactory(new FakeLaneforgeDirectories(store.DataRoot), Options.Create(new StoreOptions()));
        var connection = connections.Open();
        connection.Execute("PRAGMA foreign_keys = OFF;");
        return connection;
    }

    private static void RebuildWithoutAutoincrement(LaneforgeConnection connection)
    {
        var table = connection.ReadStrings("SELECT sql FROM sqlite_schema WHERE type = 'table' AND name = 'agent_events';")[0];
        var indexes = connection.ReadStrings("SELECT sql FROM sqlite_schema WHERE type = 'index' AND tbl_name = 'agent_events' AND sql IS NOT NULL;");
        connection.Execute("DROP TABLE agent_events;");
        connection.Execute(table.Replace(" AUTOINCREMENT", "", StringComparison.OrdinalIgnoreCase));
        foreach (var index in indexes)
        {
            connection.Execute(index);
        }
    }

    private void Commit(LaneforgeConnection connection)
    {
        using var transaction = connection.BeginImmediate();
        var table = connection.Table<AgentEventRecord>();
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
