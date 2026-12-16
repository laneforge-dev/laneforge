using System.Text;
using Laneforge.Agents.Codex.Observed;

namespace Laneforge.Agents.UnitTests.Codex;

public sealed class CodexObservedParserTests
{
    [Fact]
    public void Rollout_reads_meta_prompt_text_usage_and_completion()
    {
        var state = new CodexObservedState();
        var events = new List<AgentEvent>();

        Parse(state, events,
            """{"timestamp":"2026-11-24T09:00:00Z","type":"session_meta","payload":{"id":"thread-1","cwd":"/repo","git":{"branch":"main"}}}""",
            """{"timestamp":"2026-11-24T09:00:01Z","type":"turn_context","payload":{"cwd":"/repo","model":"gpt-5-codex"}}""",
            """{"timestamp":"t","type":"response_item","payload":{"type":"message","role":"user","content":[{"type":"input_text","text":"fix the bug"}]}}""",
            """{"timestamp":"t","type":"response_item","payload":{"type":"message","role":"assistant","content":[{"type":"output_text","text":"done"}]}}""",
            TokenCount(1000, 600, 100, 20, 1100, 1000, 600, 100, 20),
            """{"timestamp":"t","type":"event_msg","payload":{"type":"task_complete"}}""");

        state.SessionId.Should().Be("thread-1");
        state.Branch.Should().Be("main");
        state.Turn.Should().Be(ObservedTurn.Completed);
        events[0].Should().Be(new PromptSent("fix the bug", []));
        events[1].Should().BeOfType<TextReceived>().Which.Text.Should().Be("done");
        var usage = events[2].Should().BeOfType<UsageReported>().Which.Usage;
        usage.InputTokens.Should().Be(400);
        usage.CachedInputTokens.Should().Be(600);
        usage.Model.Should().Be("gpt-5-codex");
    }

    [Fact]
    public void Guardian_review_rollout_has_no_session()
    {
        var state = new CodexObservedState();

        Parse(state, [], """{"timestamp":"t","type":"session_meta","payload":{"id":"review","cwd":"/repo","thread_source":"guardian_review"}}""");

        state.SessionId.Should().BeNull();
    }

    [Fact]
    public void Function_call_and_output_become_tool_events()
    {
        var events = new List<AgentEvent>();

        Parse(new CodexObservedState(), events,
            """{"timestamp":"t","type":"response_item","payload":{"type":"function_call","name":"exec_command","arguments":"{\"cmd\":[\"bash\",\"-lc\",\"ls -la\"],\"workdir\":\"/repo\"}","call_id":"call-1"}}""",
            """{"timestamp":"t","type":"response_item","payload":{"type":"function_call_output","call_id":"call-1","output":"Exit code: 1\nWall time: 0.5 seconds\nOutput:\nnope"}}""");

        var started = events[0].Should().BeOfType<ToolStarted>().Which.Call;
        started.Name.Should().Be("commandExecution");
        started.Input.Should().Be("""{"command":"ls -la","cwd":"/repo"}""");
        var finished = events[1].Should().BeOfType<ToolFinished>().Which;
        finished.Text.Should().Be("nope");
        finished.IsError.Should().BeTrue();
        finished.ResultData.Should().Be("""{"exitCode":1,"durationMs":500}""");
    }

    [Theory]
    [InlineData("""{"timestamp":"t","type":"event_msg","payload":{"type":"turn_aborted"}}""", ObservedTurn.Aborted)]
    [InlineData("""{"timestamp":"t","type":"event_msg","payload":{"type":"task_started"}}""", ObservedTurn.Open)]
    [InlineData("""{"timestamp":"t","type":"response_item","payload":{"type":"function_call","name":"exec_command","arguments":"{\"cmd\":[\"ls\"]}","call_id":"call-1"}}""", ObservedTurn.Open)]
    [InlineData("""{"timestamp":"t","type":"response_item","payload":{"type":"message","role":"user","content":[{"type":"input_text","text":"again"}]}}""", ObservedTurn.Open)]
    [InlineData("""{"timestamp":"t","type":"response_item","payload":{"type":"message","role":"assistant","content":[{"type":"output_text","text":"late"}]}}""", ObservedTurn.Completed)]
    public void The_line_after_a_completed_turn_decides_its_state(string line, ObservedTurn expected)
    {
        var state = new CodexObservedState();

        Parse(state, [], """{"timestamp":"t","type":"event_msg","payload":{"type":"task_complete"}}""", line);

        state.Turn.Should().Be(expected);
    }

    private static void Parse(CodexObservedState state, List<AgentEvent> events, params string[] lines)
    {
        var parser = new CodexObservedLineParser();
        foreach (var line in lines)
        {
            parser.Parse(Encoding.UTF8.GetBytes(line), state, events);
        }
    }

    internal static string TokenCount(long totalInput, long totalCached, long totalOutput, long totalReasoning, long totalTokens, long lastInput, long lastCached, long lastOutput, long lastReasoning) =>
        "{\"timestamp\":\"2026-11-24T09:00:05Z\",\"type\":\"event_msg\",\"payload\":{\"type\":\"token_count\",\"info\":{"
        + $"\"total_token_usage\":{{\"input_tokens\":{totalInput},\"cached_input_tokens\":{totalCached},\"output_tokens\":{totalOutput},\"reasoning_output_tokens\":{totalReasoning},\"total_tokens\":{totalTokens}}},"
        + $"\"last_token_usage\":{{\"input_tokens\":{lastInput},\"cached_input_tokens\":{lastCached},\"output_tokens\":{lastOutput},\"reasoning_output_tokens\":{lastReasoning},\"total_tokens\":{lastInput + lastOutput}}},"
        + "\"model_context_window\":272000}}}";
}
