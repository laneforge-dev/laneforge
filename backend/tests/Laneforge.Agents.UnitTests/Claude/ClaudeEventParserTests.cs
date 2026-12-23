using System.Text;
using Laneforge.Agents.Claude.Parsing;
using Laneforge.Agents.Claude.Sessions;
using Laneforge.Testing.Files;

namespace Laneforge.Agents.UnitTests.Claude;

public sealed class ClaudeEventParserTests
{
    private const string Init = """{"type":"system","subtype":"init","session_id":"s1"}""";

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
    public void First_turn_after_a_resume_counts_only_the_cost_beyond_the_restored_total()
    {
        _state.RestoredTotalCost = 0.50;

        var stopped = Parse(Result("0.56"));
        var next = Parse(Result("0.60"));

        Cost(stopped).Should().BeApproximately(0.06, 1e-9);
        Cost(next).Should().BeApproximately(0.04, 1e-9);
    }

    [Fact]
    public void First_turn_after_a_resume_without_a_restored_cost_counts_the_whole_total()
    {
        _state.RestoredTotalCost = 0.50;

        Cost(Parse(Result("0.03"))).Should().BeApproximately(0.03, 1e-9);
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
    public void Usage_names_the_model_of_the_turn_when_an_earlier_turn_cost_more()
    {
        Parse(ModelResult("0.36", """{"sonnet":{"costUSD":0.36,"contextWindow":200000}}"""));

        var usage = TurnUsage(Parse(ModelResult("0.365", """{"sonnet":{"costUSD":0.36,"contextWindow":200000},"haiku":{"costUSD":0.005,"contextWindow":1000000}}""")));

        usage.Model.Should().Be("haiku");
        usage.ContextWindow.Should().Be(1000000);
    }

    [Fact]
    public void Usage_names_the_most_expensive_model_of_a_later_turn_with_a_subagent()
    {
        Parse(ModelResult("0.50", """{"haiku":{"costUSD":0.50,"contextWindow":1000000}}"""));

        var usage = TurnUsage(Parse(ModelResult("0.71", """{"haiku":{"costUSD":0.51,"contextWindow":1000000},"opus":{"costUSD":0.20,"contextWindow":200000}}""")));

        usage.Model.Should().Be("opus");
        usage.ContextWindow.Should().Be(200000);
    }

    [Fact]
    public void First_turn_after_a_resume_names_the_model_the_agent_reports_for_the_turn()
    {
        _state.RestoredTotalCost = 0.36;

        var usage = TurnUsage(Parse(ModelResult(
            "0.365",
            """{"sonnet":{"costUSD":0.36,"contextWindow":200000},"haiku":{"costUSD":0.005,"contextWindow":1000000}}""",
            """{"haiku":{"costUSD":0.005,"contextWindow":1000000}}""")));

        usage.Model.Should().Be("haiku");
        usage.ContextWindow.Should().Be(1000000);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("""{"claude-sonnet-5-6":{"costUSD":0.36,"contextWindow":200000},"claude-haiku-5-5":{"costUSD":0.005,"contextWindow":1000000}}""")]
    public void First_turn_after_a_resume_falls_back_to_the_model_that_answered(string? sinceLastResult)
    {
        _state.RestoredTotalCost = 0.36;

        var usage = TurnUsage(Parse(
            """{"type":"assistant","message":{"model":"claude-haiku-5-5","content":[]}}""",
            ModelResult("0.365", """{"claude-sonnet-5-6":{"costUSD":0.36,"contextWindow":200000},"claude-haiku-5-5":{"costUSD":0.005,"contextWindow":1000000}}""", sinceLastResult)));

        usage.Model.Should().Be("claude-haiku-5-5");
        usage.ContextWindow.Should().Be(1000000);
    }

    [Fact]
    public void Second_turn_after_a_resume_is_compared_with_the_first()
    {
        _state.RestoredTotalCost = 0.36;
        Parse(ModelResult("0.365", """{"sonnet":{"costUSD":0.36},"haiku":{"costUSD":0.005}}"""));

        TurnUsage(Parse(ModelResult("0.37", """{"sonnet":{"costUSD":0.36},"haiku":{"costUSD":0.01}}"""))).Model.Should().Be("haiku");
    }

    [Fact]
    public void A_failed_result_without_costs_keeps_the_restored_total_for_the_next_turn()
    {
        _state.RestoredTotalCost = 0.50;

        Parse(Result("0"));

        Cost(Parse(Result("0.56"))).Should().BeApproximately(0.06, 1e-9);
    }

    [Fact]
    public void A_restored_total_that_differs_only_by_rounding_is_not_counted_again()
    {
        _state.RestoredTotalCost = 0.3 + 1e-16;

        Cost(Parse(Result("0.29999999999999999"))).Should().BeApproximately(0, 1e-9);
    }

    [Theory]
    [InlineData("haiku", "claude-sonnet-5-6", "claude-sonnet-5-6")]
    [InlineData("haiku", "claude-haiku-5-5", null)]
    [InlineData("haiku", "claude-haiku-5-5-20261001", null)]
    [InlineData("haiku", "my-gateway-model", null)]
    [InlineData("haiku", "<synthetic>", null)]
    [InlineData("claude-opus-4-1", "claude-opus-5-5", "claude-opus-5-5")]
    [InlineData("claude-opus-5-5[1m]", "claude-opus-5-5", null)]
    [InlineData("claude-haiku-5-5", "claude-haiku-5-5-20261001", null)]
    [InlineData("my-gateway-model", "claude-sonnet-5-6", null)]
    [InlineData(null, "claude-sonnet-5-6", null)]
    public void A_turn_answered_by_another_model_than_the_chosen_one_names_it(string? chosen, string answered, string? expected)
    {
        _state.SelectedModel = chosen;

        TurnUsage(Parse(Init, Answer(answered), Result("0.01"))).SubstituteModel.Should().Be(expected);
    }

    [Fact]
    public void A_substitute_model_is_named_only_for_its_turn()
    {
        _state.SelectedModel = "haiku";
        Parse(Init, Answer("claude-sonnet-5-6"), Answer("claude-haiku-5-5"), Result("0.36")).OfType<UsageReported>().Single().Usage.SubstituteModel.Should().Be("claude-sonnet-5-6");

        TurnUsage(Parse(Init, Answer("claude-haiku-5-5"), Result("0.365"))).SubstituteModel.Should().BeNull();
    }

    [Fact]
    public void A_subagent_on_another_model_is_not_a_substitute()
    {
        _state.SelectedModel = "haiku";

        var events = Parse(
            Init,
            """{"type":"assistant","parent_tool_use_id":"t1","message":{"model":"claude-opus-5-5","content":[]}}""",
            Answer("claude-haiku-5-5"),
            Result("0.01"));

        TurnUsage(events).SubstituteModel.Should().BeNull();
    }

    [Fact]
    public void Choosing_a_model_during_a_turn_does_not_make_the_running_one_a_substitute()
    {
        _state.SelectedModel = "haiku";
        Parse(Init);
        _state.SelectedModel = "opus";

        TurnUsage(Parse(Answer("claude-haiku-5-5"), Result("0.01"))).SubstituteModel.Should().BeNull();
    }

    [Fact]
    public void Failed_turn_reports_the_error_and_ends_failed()
    {
        var events = Parse("""{"type":"result","is_error":true,"result":"boom"}""");

        events.Should().HaveCount(3);
        events[0].Should().BeOfType<ErrorRaised>().Which.Detail.Should().Be("boom");
        events.OfType<StatusChanged>().Select(changed => changed.Status).Should().Equal(AgentStatus.Idle, AgentStatus.Failed);
    }

    [Fact]
    public void Failed_turn_without_a_result_reports_the_listed_errors()
    {
        var events = Parse("""{"type":"result","subtype":"error_during_execution","is_error":true,"errors":["first","second"]}""");

        events.OfType<ErrorRaised>().Should().ContainSingle().Which.Detail.Should().Be("first\nsecond");
    }

    [Fact]
    public void Error_before_the_resumed_session_starts_reports_a_failed_resume()
    {
        var state = new ClaudeSessionState("s1", null);

        var events = ParseWith(state, """{"type":"result","is_error":true,"errors":["No conversation found with session ID: s1"]}""");

        var error = events.OfType<ErrorRaised>().Should().ContainSingle().Which;
        error.Code.Should().Be(AgentsErrorCodes.ResumeFailed);
        error.Detail.Should().Be("No conversation found with session ID: s1");
    }

    [Fact]
    public void Session_that_starts_after_a_failed_resume_clears_the_reported_failure()
    {
        var state = new ClaudeSessionState("s1", null);

        ParseWith(state, """{"type":"result","is_error":true,"errors":["overloaded"]}""");
        ParseWith(state, """{"type":"system","subtype":"init","session_id":"s1"}""");

        state.ResumePending.Should().BeFalse();
        state.ResumeFailureReported.Should().BeFalse();
    }

    [Fact]
    public void Error_after_the_resumed_session_started_is_a_failed_turn()
    {
        var state = new ClaudeSessionState("s1", null);

        var events = ParseWith(
            state,
            """{"type":"system","subtype":"init","session_id":"s1"}""",
            """{"type":"result","is_error":true,"result":"boom"}""");

        events.OfType<ErrorRaised>().Should().ContainSingle().Which.Code.Should().Be(AgentsErrorCodes.TurnFailed);
    }

    [Fact]
    public void Interrupted_turn_ends_without_an_error_once()
    {
        _state.InterruptRequested = true;

        var interrupted = Parse("""{"type":"result","is_error":true}""");

        interrupted.OfType<ErrorRaised>().Should().BeEmpty();
        interrupted.OfType<StatusChanged>().Select(changed => changed.Status).Should().Equal(AgentStatus.Idle);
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
        events[^1].Should().BeOfType<StatusChanged>().Which.Status.Should().Be(AgentStatus.Failed);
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

    [Fact]
    public void A_rate_limit_event_reports_the_limiting_window()
    {
        var events = Parse("""{"type":"rate_limit_event","session_id":"s1","rate_limit_info":{"status":"allowed_warning","resetsAt":1766156400,"rateLimitType":"five_hour","utilization":0.92}}""");

        var reading = events.Should().ContainSingle().Which.Should().BeOfType<UsageLimitsReported>().Subject.Reading;
        reading.LimitReached.Should().BeFalse();
        reading.Windows.Should().ContainSingle().Which.Should().Match<UsageLimitWindow>(window =>
            window.Id == "claude:session"
            && window.Kind == UsageLimitWindowKind.Session
            && Math.Abs(window.UsedPercent - 92) < 1e-9
            && window.ResetsAt == DateTimeOffset.FromUnixTimeSeconds(1766156400));
    }

    [Fact]
    public void A_rejected_rate_limit_event_reports_the_reached_limit()
    {
        var events = Parse("""{"type":"rate_limit_event","rate_limit_info":{"status":"rejected","resetsAt":1766156400,"rateLimitType":"seven_day_opus","utilization":1}}""");

        var reading = events.OfType<UsageLimitsReported>().Single().Reading;
        reading.LimitReached.Should().BeTrue();
        reading.Windows.Single().Should().Match<UsageLimitWindow>(window => window.Id == "claude:weekly:Opus" && window.UsedPercent == 100 && window.Scope == "Opus");
    }

    [Theory]
    [InlineData("""{"type":"rate_limit_event","rate_limit_info":{"status":"allowed"}}""")]
    [InlineData("""{"type":"rate_limit_event","rate_limit_info":{"status":"allowed","rateLimitType":"overage","utilization":0.5}}""")]
    [InlineData("""{"type":"rate_limit_event"}""")]
    public void Rate_limit_events_without_a_known_window_report_nothing(string line) => Parse(line).Should().BeEmpty();

    private static string Answer(string model) => $$$"""{"type":"assistant","message":{"model":"{{{model}}}","content":[]}}""";

    private static string ModelResult(string total, string modelUsage, string? sinceLastResult = null) =>
        $$$"""{"type":"result","is_error":false,"total_cost_usd":{{{total}}},"usage":{"input_tokens":1,"output_tokens":1},"modelUsage":{{{modelUsage}}},"model_usage_since_last_result":{{{sinceLastResult ?? "null"}}}}""";

    private static AgentUsage TurnUsage(List<AgentEvent> events) => events.OfType<UsageReported>().Single().Usage;

    private static string Result(string total) =>
        $$$"""{"type":"result","session_id":"s1","is_error":false,"total_cost_usd":{{{total}}},"usage":{"input_tokens":1,"output_tokens":1}}""";

    private static double Cost(List<AgentEvent> events) => events.OfType<UsageReported>().Single().Cost.TurnUsd!.Value;

    private List<AgentEvent> Parse(params string[] lines) => ParseWith(_state, lines);

    private static List<AgentEvent> ParseWith(ClaudeSessionState state, params string[] lines)
    {
        var events = new List<AgentEvent>();
        foreach (var line in lines)
        {
            ClaudeEventParser.Parse(Encoding.UTF8.GetBytes(line), state, events);
        }

        return events;
    }
}
