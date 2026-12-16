using Laneforge.Agents.Claude;
using Laneforge.Agents.Claude.Observed;
using Laneforge.Agents.Common.Observed;
using Laneforge.Testing.Environment;

namespace Laneforge.Agents.UnitTests.Claude;

public sealed class ClaudeObservedUsageAcrossChunksTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "laneforge-tests", Guid.NewGuid().ToString("N"));
    private readonly CountingBufferPool _pool = new();

    [Fact]
    public async Task Usage_of_one_message_split_across_two_reads_is_counted_once()
    {
        Directory.CreateDirectory(_directory);
        var path = Path.Combine(_directory, "session.jsonl");
        await File.WriteAllTextAsync(path, Assistant("msg_1", "2026-11-24T10:00:00Z", 10, 5) + "\n", TestContext.Current.CancellationToken);
        var files = new ObservedLogFiles(_pool, Options.Create(new ObservedOptions()));
        var sessions = new ClaudeObservedSessions(new ClaudeLocations(new TestUserEnvironment(_directory)), files, new ObservedCatalog(files, Options.Create(new ObservedOptions())));

        var first = await sessions.ReadAsync(ObservedLogFiles.Describe(path)!, null, AgentSettings.Default, TestContext.Current.CancellationToken);
        await File.AppendAllTextAsync(path, Assistant("msg_1", "2026-11-24T10:00:02Z", 10, 40) + "\n", TestContext.Current.CancellationToken);
        var second = await sessions.ReadAsync(ObservedLogFiles.Describe(path)!, first.Next, AgentSettings.Default, TestContext.Current.CancellationToken);

        (OutputTokens(first) + OutputTokens(second)).Should().Be(40);
        _pool.HaveNoOutstandingRentals();
    }

    public void Dispose() => Laneforge.Testing.Files.TestDirectory.Delete(_directory);

    private static long OutputTokens(ObservedChunk chunk) => chunk.Events.OfType<UsageReported>().Sum(usage => usage.Usage.OutputTokens);

    private static string Assistant(string id, string timestamp, long input, long output) =>
        "{\"type\":\"assistant\",\"sessionId\":\"s\",\"cwd\":\"/repo\",\"isSidechain\":false"
        + ",\"timestamp\":\"" + timestamp + "\",\"message\":{\"id\":\"" + id + "\",\"model\":\"claude-sonnet-5-5\",\"content\":[{\"type\":\"text\",\"text\":\"hi\"}],"
        + "\"usage\":{\"input_tokens\":" + input + ",\"output_tokens\":" + output
        + ",\"cache_read_input_tokens\":1000,\"cache_creation_input_tokens\":200,\"cache_creation\":{\"ephemeral_5m_input_tokens\":150,\"ephemeral_1h_input_tokens\":50}}}}";
}
