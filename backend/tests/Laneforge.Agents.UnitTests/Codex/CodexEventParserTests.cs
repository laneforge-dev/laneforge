using System.Text;
using Laneforge.Agents.Codex.AppServer;
using Laneforge.Agents.Codex.Parsing;
using Laneforge.Agents.Codex.Sessions;

namespace Laneforge.Agents.UnitTests.Codex;

public sealed class CodexEventParserTests
{
    [Fact]
    public void Turn_reports_running_text_usage_delta_and_idle()
    {
        var state = new CodexSessionState("/repo") { ThreadId = "thread-1", Model = "gpt-5" };
        var events = new List<AgentEvent>();

        Parse(CodexMethod.ThreadTokenUsageUpdated, """{"tokenUsage":{"total":{"inputTokens":1000,"cachedInputTokens":400,"outputTokens":50,"reasoningOutputTokens":5}}}""", state, events);
        Parse(CodexMethod.TurnStarted, """{"turn":{"id":"turn-1"}}""", state, events);
        Parse(CodexMethod.ItemCompleted, """{"item":{"type":"agentMessage","id":"m","text":"hello"}}""", state, events);
        Parse(CodexMethod.ThreadTokenUsageUpdated, """{"tokenUsage":{"total":{"inputTokens":1600,"cachedInputTokens":800,"outputTokens":80,"reasoningOutputTokens":9},"last":{"inputTokens":600},"modelContextWindow":272000}}""", state, events);
        state.ActiveTurnId.Should().Be("turn-1");
        Parse(CodexMethod.TurnCompleted, """{"turn":{"id":"turn-1","status":"completed"}}""", state, events);

        events.Should().HaveCount(4);
        events[0].Should().Be(new StatusChanged(AgentStatus.Running, "thread-1", null));
        events[1].Should().BeOfType<TextReceived>().Which.Text.Should().Be("hello");
        var usage = events[2].Should().BeOfType<UsageReported>().Which.Usage;
        usage.InputTokens.Should().Be(200);
        usage.CachedInputTokens.Should().Be(400);
        usage.OutputTokens.Should().Be(30);
        usage.ReasoningTokens.Should().Be(4);
        usage.ContextTokens.Should().Be(600);
        usage.ContextWindow.Should().Be(272000);
        usage.Model.Should().Be("gpt-5");
        events[3].Should().Be(new StatusChanged(AgentStatus.Idle, "thread-1", null));
        state.ActiveTurnId.Should().BeNull();
    }

    [Fact]
    public void Failed_turn_raises_error_before_idle()
    {
        var state = new CodexSessionState("/repo") { ThreadId = "t" };
        var events = new List<AgentEvent>();

        Parse(CodexMethod.TurnCompleted, """{"turn":{"id":"x","status":"failed","error":{"message":"boom"}}}""", state, events);

        events.Should().Equal(new ErrorRaised(Detail: "boom"), new StatusChanged(AgentStatus.Idle, "t", null), new StatusChanged(AgentStatus.Failed, "t", null));
    }

    [Fact]
    public void Failed_turn_does_not_repeat_the_reported_error()
    {
        var state = new CodexSessionState("/repo") { ThreadId = "t" };
        var events = new List<AgentEvent>();

        Parse(CodexMethod.Error, """{"error":{"message":"boom","additionalDetails":"offline"},"willRetry":false}""", state, events);
        Parse(CodexMethod.TurnCompleted, """{"turn":{"id":"x","status":"failed","error":{"message":"boom"}}}""", state, events);
        Parse(CodexMethod.TurnCompleted, """{"turn":{"id":"y","status":"failed","error":{"message":"boom"}}}""", state, events);

        events.OfType<ErrorRaised>().Select(error => error.Detail).Should().Equal("boom offline", "boom");
    }

    [Fact]
    public void Error_notification_with_retry_schedules_retry()
    {
        var events = new List<AgentEvent>();

        Parse(CodexMethod.Error, """{"error":{"message":"overloaded","additionalDetails":"try later"},"willRetry":true}""", new CodexSessionState("/repo"), events);

        events.Should().Equal(new RetryScheduled(Detail: "overloaded try later"));
    }

    [Fact]
    public void Command_execution_becomes_tool_started_and_finished()
    {
        var events = new List<AgentEvent>();

        Parse(CodexMethod.ItemCompleted, """{"item":{"type":"commandExecution","id":"cmd-1","command":"ls","status":"completed","aggregatedOutput":"a\n","exitCode":2,"durationMs":5,"commandActions":[]}}""", new CodexSessionState("/repo"), events);

        var started = events[0].Should().BeOfType<ToolStarted>().Which.Call;
        started.Name.Should().Be("commandExecution");
        started.Category.Should().Be(AgentToolCategory.Command);
        started.Input.Should().Be("""{"command":"ls"}""");
        var finished = events[1].Should().BeOfType<ToolFinished>().Which;
        finished.IsError.Should().BeTrue();
        finished.Text.Should().Be("a\n");
        finished.ResultData.Should().Be("""{"exitCode":2,"durationMs":5}""");
    }

    [Fact]
    public void Started_command_is_reported_live_and_finished_on_completion()
    {
        var state = new CodexSessionState("/repo");
        var events = new List<AgentEvent>();

        Parse(CodexMethod.ItemStarted, """{"item":{"type":"commandExecution","id":"cmd-1","command":"sleep 30","status":"inProgress","commandActions":[]}}""", state, events);

        var started = events.Should().ContainSingle().Which.Should().BeOfType<ToolStarted>().Which.Call;
        started.ToolUseId.Should().Be("cmd-1");
        started.Name.Should().Be("commandExecution");
        started.Input.Should().Be("""{"command":"sleep 30"}""");

        Parse(CodexMethod.ItemCompleted, """{"item":{"type":"commandExecution","id":"cmd-1","command":"sleep 30","status":"completed","aggregatedOutput":"done\n","exitCode":0,"durationMs":30000,"commandActions":[]}}""", state, events);

        events.OfType<ToolStarted>().Should().ContainSingle();
        var finished = events[^1].Should().BeOfType<ToolFinished>().Which;
        finished.ToolUseId.Should().Be("cmd-1");
        finished.Text.Should().Be("done\n");
        finished.IsError.Should().BeFalse();
        state.StartedItems.Should().BeEmpty();
    }

    [Fact]
    public void Started_image_generation_is_not_repeated_on_completion()
    {
        var state = new CodexSessionState("/repo");
        var events = new List<AgentEvent>();

        Parse(CodexMethod.ItemStarted, """{"item":{"type":"imageGeneration","id":"ig-1","status":"inProgress"}}""", state, events);
        Parse(CodexMethod.ItemCompleted, """{"item":{"type":"imageGeneration","id":"ig-1","status":"failed","failure":{"type":"usageLimitExceeded","resetsAt":17}}}""", state, events);

        events.OfType<ToolStarted>().Should().ContainSingle();
        var finished = events.OfType<ToolFinished>().Single();
        finished.IsError.Should().BeTrue();
        finished.ResultData.Should().Be("""{"status":"failed","revisedPrompt":null,"failure":{"type":"usageLimitExceeded","resetsAt":17}}""");
    }

    [Fact]
    public void Rate_limit_update_reports_usage_limits()
    {
        var events = new List<AgentEvent>();

        Parse(CodexMethod.AccountRateLimitsUpdated, """{"rateLimits":{"limitId":"codex","primary":{"usedPercent":42,"windowDurationMins":300,"resetsAt":1796673662}}}""", new CodexSessionState("/repo"), events);

        var reading = events.Should().ContainSingle().Which.Should().BeOfType<UsageLimitsReported>().Which.Reading;
        reading.Windows.Should().ContainSingle().Which.UsedPercent.Should().Be(42);
    }

    private static void Parse(CodexMethod method, string json, CodexSessionState state, List<AgentEvent> events) =>
        CodexEventParser.Parse(method, Encoding.UTF8.GetBytes(json), state, events);
}
