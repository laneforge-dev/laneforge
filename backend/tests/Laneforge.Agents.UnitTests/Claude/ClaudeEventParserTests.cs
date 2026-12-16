using System.Text;
using Laneforge.Agents.Claude.Parsing;
using Laneforge.Agents.Claude.Sessions;
using Laneforge.Testing.Files;

namespace Laneforge.Agents.UnitTests.Claude;

public sealed class ClaudeEventParserTests
{
    private readonly ClaudeSessionState _state = new(null, null);

    [Theory]
    [InlineData("")]
    [InlineData("not json")]
    [InlineData("[]")]
    [InlineData("""{"type":"assistant","message":""")]
    [InlineData("""{"type":"something-new","value":1}""")]
    [InlineData("""{"type":"system","subtype":"hook_started"}""")]
    public void Unknown_and_broken_lines_are_skipped(string line) => Parse(line).Should().BeEmpty();

    [Fact]
    public void Init_sets_the_session_and_starts_the_turn()
    {
        var events = Parse("""{"type":"system","subtype":"init","session_id":"s1","model":"claude-opus-5-5","cwd":"/repo"}""");

        events.Should().Equal(new StatusChanged(AgentStatus.Running, "s1", null));
        _state.ExternalSessionId.Should().Be("s1");
        _state.Model.Should().Be("claude-opus-5-5");
    }

    [Fact]
    public void Assistant_blocks_become_thinking_text_and_tool_events_in_order()
    {
        var events = Parse(
            """
            {"type":"assistant","session_id":"s1","message":{"content":[{"type":"thinking","thinking":"plan"},{"type":"text","text":"editing"},{"type":"tool_use","id":"t1","name":"Edit","input":{"file_path":"src/a.cs"}},{"type":"tool_use","id":"t2","name":"Bash","input":{"command":"ls"}}]}}
            """);

        events.Select(agentEvent => agentEvent.GetType()).Should().Equal(typeof(ThinkingReceived), typeof(TextReceived), typeof(ToolStarted), typeof(FileChanged), typeof(ToolStarted));
        events[3].Should().Be(new FileChanged("src/a.cs", "t1"));
    }

    [Fact]
    public void Tool_results_join_text_parts_and_keep_the_error_flag()
    {
        var events = Parse(
            """
            {"type":"user","message":{"content":[{"type":"tool_result","tool_use_id":"t1","content":"plain"},{"type":"tool_result","tool_use_id":"t2","is_error":true,"content":[{"type":"text","text":"a"},{"type":"text","text":"b"}]}]}}
            """);

        events.OfType<ToolFinished>().Select(finished => (finished.ToolUseId, finished.Text, finished.IsError)).Should().Equal(("t1", "plain", false), ("t2", "a\nb", true));
    }

    [Fact]
    public void Turn_cost_is_the_difference_to_the_previous_total()
    {
        var first = Parse(Result("0.10"));
        var second = Parse(Result("0.25"));
        var lower = Parse(Result("0.05"));

        Cost(first).Should().BeApproximately(0.10, 1e-9);
        Cost(second).Should().BeApproximately(0.15, 1e-9);
        Cost(lower).Should().Be(0);
        second.OfType<UsageReported>().Single().Cost.TotalUsd.Should().Be(0.25);
        second[^1].Should().Be(new StatusChanged(AgentStatus.Idle, "s1", null));
    }

    [Fact]
    public void Usage_names_the_most_expensive_model_and_the_context_of_the_last_message()
    {
        Parse("""{"type":"assistant","message":{"model":"small","usage":{"input_tokens":10,"cache_read_input_tokens":20,"cache_creation_input_tokens":30},"content":[]}}""");

        var usage = Parse(
            """
            {"type":"result","is_error":false,"usage":{"input_tokens":1,"cache_read_input_tokens":2,"cache_creation_input_tokens":3,"output_tokens":4,"cache_creation":{"ephemeral_1h_input_tokens":5}},"modelUsage":{"small":{"costUSD":0.01,"contextWindow":100},"large":{"costUSD":0.5,"contextWindow":200000}}}
            """).OfType<UsageReported>().Single().Usage;

        usage.Should().Be(new AgentUsage("large", 1, 2, 3, 4, 0, 5, 60, 200000, null, null, null));
    }

    [Fact]
    public void Failed_turn_reports_the_error_before_idle()
    {
        var events = Parse("""{"type":"result","is_error":true,"result":"boom"}""");

        events.Should().HaveCount(2);
        events[0].Should().BeOfType<ErrorRaised>().Which.Detail.Should().Be("boom");
        events[1].Should().BeOfType<StatusChanged>().Which.Status.Should().Be(AgentStatus.Idle);
    }

    [Fact]
    public void Interrupted_turn_ends_without_an_error_once()
    {
        _state.InterruptRequested = true;

        Parse("""{"type":"result","is_error":true}""").OfType<ErrorRaised>().Should().BeEmpty();
        Parse("""{"type":"result","is_error":true,"result":"later"}""").OfType<ErrorRaised>().Should().ContainSingle();
    }

    [Fact]
    public void Api_error_is_reported_once()
    {
        var events = Parse(
            """{"type":"assistant","error":"server_error","message":{"content":[{"type":"text","text":"API Error: 529"}]}}""",
            """{"type":"result","is_error":true,"result":"API Error: 529"}""");

        events.OfType<ErrorRaised>().Should().ContainSingle().Which.Detail.Should().Be("API Error: 529");
        events.OfType<TextReceived>().Should().BeEmpty();
        events[^1].Should().BeOfType<StatusChanged>().Which.Status.Should().Be(AgentStatus.Idle);
    }

    [Fact]
    public void Retry_reports_status_and_attempts()
    {
        var retry = Parse("""{"type":"system","subtype":"api_retry","attempt":2,"max_retries":10,"error_status":529,"error":"overloaded"}""")
            .Should().ContainSingle().Which.Should().BeOfType<RetryScheduled>().Which;

        retry.Detail.Should().Be("overloaded");
        retry.Values!["status"].Should().Be("529");
        retry.Values["attempt"].Should().Be("2");
        retry.Values["maxAttempts"].Should().Be("10");
    }

    [Fact]
    public void Permission_request_opens_and_cancel_closes_it_once()
    {
        const string cancel = """{"type":"control_cancel_request","request_id":"p1"}""";
        var opened = Parse(
            """
            {"type":"control_request","request_id":"p1","request":{"subtype":"can_use_tool","tool_name":"Bash","tool_use_id":"t1","input":{"command":"ls","description":"List"},"permission_suggestions":[{"type":"addRules"}]}}
            """).Should().ContainSingle().Which.Should().BeOfType<InputRequested>().Which.Request;

        opened.RequestId.Should().Be("p1");
        opened.Kind.Should().Be(PendingInputKind.Approval);
        opened.Action.Should().Be(PendingInputAction.RunCommand);
        opened.ToolUseId.Should().Be("t1");
        Parse(cancel).Should().Equal(new InputClosed("p1", PendingInputStatus.Cancelled));
        Parse(cancel).Should().BeEmpty();
    }

    [Theory]
    [InlineData("stream-success.jsonl", 1)]
    [InlineData("stream-queued.jsonl", 2)]
    public void Recorded_streams_end_every_turn_idle(string fixture, int turns)
    {
        var events = Parse(Golden.Text($"ClaudeCode/{fixture}").Split('\n'));

        events.OfType<TextReceived>().Should().NotBeEmpty();
        events.OfType<StatusChanged>().Count(changed => changed.Status == AgentStatus.Idle).Should().Be(turns);
        events.OfType<ErrorRaised>().Should().BeEmpty();
    }

    private static string Result(string total) =>
        $$$"""{"type":"result","session_id":"s1","is_error":false,"total_cost_usd":{{{total}}},"usage":{"input_tokens":1,"output_tokens":1}}""";

    private static double Cost(List<AgentEvent> events) => events.OfType<UsageReported>().Single().Cost.TurnUsd!.Value;

    private List<AgentEvent> Parse(params string[] lines)
    {
        var events = new List<AgentEvent>();
        foreach (var line in lines)
        {
            ClaudeEventParser.Parse(Encoding.UTF8.GetBytes(line), _state, events);
        }

        return events;
    }
}
