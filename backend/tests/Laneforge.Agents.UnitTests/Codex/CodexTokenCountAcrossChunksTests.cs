using Laneforge.Agents.Codex;
using Laneforge.Agents.Codex.Observed;
using Laneforge.Agents.Common.Observed;
using Laneforge.Testing.Environment;

namespace Laneforge.Agents.UnitTests.Codex;

public sealed class CodexTokenCountAcrossChunksTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "laneforge-tests", Guid.NewGuid().ToString("N"));
    private readonly CountingBufferPool _pool = new();

    [Fact]
    public async Task Token_count_repeated_after_a_read_boundary_is_counted_once()
    {
        Directory.CreateDirectory(_directory);
        var path = Path.Combine(_directory, "rollout-2026-11-24T09-00-00-thread-1.jsonl");
        var meta = """{"timestamp":"2026-11-24T09:00:00Z","type":"session_meta","payload":{"id":"thread-1","cwd":"/repo"}}""";
        var count = CodexObservedParserTests.TokenCount(1000, 600, 100, 20, 1100, 1000, 600, 100, 20);
        await File.WriteAllTextAsync(path, meta + "\n" + count + "\n", TestContext.Current.CancellationToken);
        var files = new ObservedLogFiles(_pool, Options.Create(new ObservedOptions()));
        var sessions = new CodexObservedSessions(new CodexLocations(new TestUserEnvironment(_directory)), files, new ObservedCatalog(files, Options.Create(new ObservedOptions())));

        var first = await sessions.ReadAsync(ObservedLogFiles.Describe(path)!, null, AgentSettings.Default, TestContext.Current.CancellationToken);
        await File.AppendAllTextAsync(path, count + "\n", TestContext.Current.CancellationToken);
        var second = await sessions.ReadAsync(ObservedLogFiles.Describe(path)!, first.Next, AgentSettings.Default, TestContext.Current.CancellationToken);

        (OutputTokens(first) + OutputTokens(second)).Should().Be(100);
        second.Restarted.Should().BeFalse();
        _pool.HaveNoOutstandingRentals();
    }

    public void Dispose() => Laneforge.Testing.Files.TestDirectory.Delete(_directory);

    private static long OutputTokens(ObservedChunk chunk) => chunk.Events.OfType<UsageReported>().Sum(usage => usage.Usage.OutputTokens);
}
