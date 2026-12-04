using Laneforge.Core.Agents.Observed;
using Laneforge.Core.Agents.Observed.Options;
using Microsoft.Extensions.Options;

namespace Laneforge.Core.UnitTests.Tests.Observed;

public sealed class ObservedUsageTests
{
    private static readonly IOptions<ObservedSessionsOptions> Options =
        Microsoft.Extensions.Options.Options.Create(new ObservedSessionsOptions());

    [Fact]
    public void ClaudeParse_Should_CountStreamedMessageOnce_When_LinesRepeatTheMessageId()
    {
        string[] lines =
        [
            """{"type":"user","sessionId":"s","cwd":"/repo","gitBranch":"lf/login","message":{"role":"user","content":"Fix login"}}""",
            Assistant("msg_1", "2026-11-24T10:00:00Z", 10, 5, false),
            Assistant("msg_1", "2026-11-24T10:00:02Z", 10, 40, false),
            Assistant("msg_2", "2026-11-24T10:01:00Z", 3, 7, true),
            Assistant("msg_3", "2026-11-24T10:02:00Z", 0, 0, false).Replace("claude-sonnet-5-5", "<synthetic>", StringComparison.Ordinal)
        ];

        var chunk = new ClaudeCodeObservedSource(Options).Parse(lines);

        var usages = chunk.Events.Where(agentEvent => agentEvent.Kind == AgentEventKind.Usage).Select(agentEvent => agentEvent.Usage!).ToArray();
        usages.Should().HaveCount(2);
        usages[0].Should().BeEquivalentTo(new AgentUsage(
            "claude-sonnet-5-5",
            10,
            1000,
            200,
            40,
            CacheWriteLongTokens: 50,
            ContextTokens: 1210,
            MessageId: "msg_1",
            OccurredAt: DateTimeOffset.Parse("2026-11-24T10:00:00Z", System.Globalization.CultureInfo.InvariantCulture),
            Branch: "lf/login"));
        usages[1].MessageId.Should().Be("msg_2");
    }

    [Fact]
    public void CodexParse_Should_ReadLastTokenUsageAndSkipRepeats_When_RolloutHasTokenCounts()
    {
        string[] lines =
        [
            """{"timestamp":"2026-11-24T09:00:00Z","type":"session_meta","payload":{"id":"thread-1","cwd":"/repo"}}""",
            """{"timestamp":"2026-11-24T09:00:01Z","type":"turn_context","payload":{"cwd":"/repo","model":"gpt-5-codex"}}""",
            TokenCount(1000, 600, 100, 20, 1100, 1000, 600, 100, 20),
            TokenCount(1000, 600, 100, 20, 1100, 1000, 600, 100, 20),
            """{"timestamp":"t","type":"event_msg","payload":{"type":"token_count","info":null}}""",
            TokenCount(2500, 1800, 300, 50, 2800, 1500, 1200, 200, 30)
        ];

        var chunk = new CodexObservedSource(Options).Parse(lines);

        var usages = chunk.Events.Where(agentEvent => agentEvent.Kind == AgentEventKind.Usage).Select(agentEvent => agentEvent.Usage!).ToArray();
        usages.Select(usage => (usage.Model, usage.InputTokens, usage.CachedInputTokens, usage.OutputTokens, usage.ReasoningTokens))
            .Should().Equal(("gpt-5-codex", 400L, 600L, 100L, 20L), ("gpt-5-codex", 300L, 1200L, 200L, 30L));
        usages[1].ContextWindow.Should().Be(272_000);
        usages[1].ContextTokens.Should().Be(1500);
    }

    private static string Assistant(string id, string timestamp, long input, long output, bool sidechain) =>
        "{\"type\":\"assistant\",\"sessionId\":\"s\",\"cwd\":\"/repo\",\"isSidechain\":" + (sidechain ? "true" : "false")
        + ",\"timestamp\":\"" + timestamp + "\",\"message\":{\"id\":\"" + id + "\",\"model\":\"claude-sonnet-5-5\",\"content\":[{\"type\":\"text\",\"text\":\"hi\"}],"
        + "\"usage\":{\"input_tokens\":" + input + ",\"output_tokens\":" + output
        + ",\"cache_read_input_tokens\":1000,\"cache_creation_input_tokens\":200,\"cache_creation\":{\"ephemeral_5m_input_tokens\":150,\"ephemeral_1h_input_tokens\":50}}}}";

    private static string TokenCount(
        long totalInput,
        long totalCached,
        long totalOutput,
        long totalReasoning,
        long totalTokens,
        long lastInput,
        long lastCached,
        long lastOutput,
        long lastReasoning) =>
        "{\"timestamp\":\"2026-11-24T09:00:05Z\",\"type\":\"event_msg\",\"payload\":{\"type\":\"token_count\",\"info\":{"
        + "\"total_token_usage\":{\"input_tokens\":" + totalInput + ",\"cached_input_tokens\":" + totalCached + ",\"output_tokens\":" + totalOutput
        + ",\"reasoning_output_tokens\":" + totalReasoning + ",\"total_tokens\":" + totalTokens + "},"
        + "\"last_token_usage\":{\"input_tokens\":" + lastInput + ",\"cached_input_tokens\":" + lastCached + ",\"output_tokens\":" + lastOutput
        + ",\"reasoning_output_tokens\":" + lastReasoning + ",\"total_tokens\":1},\"model_context_window\":272000}}}";
}
