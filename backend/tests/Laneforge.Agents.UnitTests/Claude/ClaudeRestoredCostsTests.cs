using Laneforge.Agents.Claude.Transcripts;
using Laneforge.Agents.Common.Observed;
using Laneforge.Testing.Environment;
using Laneforge.Testing.Files;

namespace Laneforge.Agents.UnitTests.Claude;

public sealed class ClaudeRestoredCostsTests : IDisposable
{
    private const string Session = "11111111-1111-4111-8111-111111111111";

    private readonly string _home = Directory.CreateTempSubdirectory("laneforge-restored-costs-").FullName;
    private readonly CountingBufferPool _pool = new();

    [Fact]
    public async Task The_last_cost_the_agent_saved_is_what_a_resume_starts_from()
    {
        Write(
            CostState("0.35"),
            """{"type":"user","message":{"content":"my \"cost-state\" is not a cost"}}""",
            CostState("0.36"),
            """{"type":"user","message":{"content":"sent before the agent was killed"}}""");

        (await FindAsync()).Should().BeApproximately(0.36, 1e-9);
    }

    [Fact]
    public async Task A_session_without_a_saved_cost_has_none()
    {
        Write("""{"type":"user","message":{"content":"one"}}""");

        (await FindAsync()).Should().BeNull();
    }

    [Fact]
    public async Task A_missing_transcript_has_no_cost() => (await FindAsync()).Should().BeNull();

    public void Dispose() => TestDirectory.Delete(_home);

    private static string CostState(string total) =>
        "{\"type\":\"cost-state\",\"sessionId\":\"" + Session + "\",\"totalCostUSD\":" + total + "}";

    private Task<double?> FindAsync()
    {
        var files = new ObservedLogFiles(_pool, Options.Create(new ObservedOptions()));
        var costs = new ClaudeRestoredCosts(new(new TestUserEnvironment(_home)), files);
        return costs.FindAsync(Session, AgentSettings.Default with { HomePath = _home }, TestContext.Current.CancellationToken);
    }

    private void Write(params string[] lines)
    {
        var folder = Directory.CreateDirectory(Path.Combine(_home, "projects", "-repo")).FullName;
        File.WriteAllLines(Path.Combine(folder, $"{Session}.jsonl"), lines);
    }
}
