using System.Text.Json;

namespace Laneforge.Core.UnitTests.Tests.Agents;

public sealed class CodexEventParserTests
{
    private const string ThreadId = "01a20543-fb63-7a52-a973-74f3ed7a9054";

    [Fact]
    public void Parse_Should_ReturnRunningWithThreadId_When_TurnStarts()
    {
        var parser = new CodexEventParser { ThreadId = ThreadId };

        var events = Parse(parser, "turn/started",
            """{"threadId":"01a20543-fb63-7a52-a973-74f3ed7a9054","turn":{"id":"01a20543-fbc8-72f2-b72d-6d5b8d160d61","rootTurnId":"01a20543-fbc8-72f2-b72d-6d5b8d160d61","items":[],"itemsView":"notLoaded","status":"inProgress","error":null,"startedAt":null,"completedAt":null,"durationMs":null}}""");

        events.Should().Equal(new AgentEvent(AgentEventKind.Status, Status: AgentSessionStatus.Running, ExternalSessionId: ThreadId));
        parser.ActiveTurnId.Should().Be("01a20543-fbc8-72f2-b72d-6d5b8d160d61");
    }

    [Theory]
    [InlineData("item/completed", """{"item":{"type":"userMessage","id":"u1","clientId":null,"content":[{"type":"text","text":"say hi","text_elements":[]}]},"threadId":"t","turnId":"x","completedAtMs":1}""")]
    [InlineData("remoteControl/status/changed", """{"status":"disabled"}""")]
    [InlineData("thread/started", """{"thread":{"id":"t"}}""")]
    [InlineData("item/agentMessage/delta", """{"delta":"hi"}""")]
    [InlineData("item/completed", """{"item":{"type":"plan","id":"p1","text":"step 1"},"threadId":"t","turnId":"x","completedAtMs":1}""")]
    [InlineData("item/completed", """{"item":{"id":"a1","text":"no type"},"threadId":"t","turnId":"x","completedAtMs":1}""")]
    [InlineData("item/completed", """{"item":{"type":"agentMessage","id":"a1","text":5},"threadId":"t","turnId":"x","completedAtMs":1}""")]
    public void Parse_Should_ReturnNothing_When_NotificationIsIgnored(string method, string parameters)
    {
        Parse(new CodexEventParser(), method, parameters).Should().BeEmpty();
    }

    [Fact]
    public void Parse_Should_ReturnRetry_When_ErrorWillBeRetried()
    {
        var events = Parse(new CodexEventParser(), "error",
            """{"error":{"message":"Reconnecting... 2/5","codexErrorInfo":{"responseStreamDisconnected":{"httpStatusCode":401}},"additionalDetails":"unexpected status 401 Unauthorized"},"willRetry":true,"threadId":"t","turnId":"x"}""");

        events.Should().Equal(new AgentEvent(AgentEventKind.Retry, Text: "Reconnecting... 2/5 unexpected status 401 Unauthorized"));
    }

    [Fact]
    public void Parse_Should_ReturnError_When_ErrorIsFinal()
    {
        var events = Parse(new CodexEventParser(), "error",
            """{"error":{"message":"Stream disconnected","codexErrorInfo":{"responseStreamDisconnected":{"httpStatusCode":401}},"additionalDetails":"unexpected status 401 Unauthorized"},"willRetry":false,"threadId":"t","turnId":"x"}""");

        events.Should().Equal(new AgentEvent(AgentEventKind.Error, Text: "Stream disconnected unexpected status 401 Unauthorized", IsError: true));
    }

    [Fact]
    public void Parse_Should_ReturnTextAndThinking_When_MessageAndReasoningComplete()
    {
        var parser = new CodexEventParser();

        var text = Parse(parser, "item/completed", """{"item":{"type":"agentMessage","id":"m1","text":"Done."},"threadId":"t","turnId":"x","completedAtMs":1}""");
        var thinking = Parse(parser, "item/completed", """{"item":{"type":"reasoning","id":"r1","summary":["Plan A","Plan B"],"content":[]},"threadId":"t","turnId":"x","completedAtMs":1}""");

        text.Should().Equal(new AgentEvent(AgentEventKind.Text, Text: "Done."));
        thinking.Should().Equal(new AgentEvent(AgentEventKind.Thinking, Text: "Plan A\nPlan B"));
    }

    [Fact]
    public void Parse_Should_ReturnToolUseAndResult_When_CommandFinishes()
    {
        var events = Parse(new CodexEventParser(), "item/completed",
            """{"item":{"type":"commandExecution","id":"c1","command":"dotnet test","commandActions":[{"type":"search","command":"rg x","query":"x","path":null}],"cwd":"/w","status":"failed","aggregatedOutput":"1 failed","exitCode":1,"durationMs":42},"threadId":"t","turnId":"x","completedAtMs":1}""");

        events.Should().Equal(
            new AgentEvent(AgentEventKind.ToolUse, ToolName: "commandExecution", ToolUseId: "c1", ToolInput: """{"command":"dotnet test"}"""),
            new AgentEvent(
                AgentEventKind.ToolResult,
                Text: "1 failed",
                ToolUseId: "c1",
                IsError: true,
                ToolResultData: """{"exitCode":1,"durationMs":42,"commandActions":[{"type":"search","command":"rg x","query":"x","path":null}]}"""));
    }

    [Fact]
    public void Parse_Should_ReturnFileChangePerPath_When_PatchApplies()
    {
        var events = Parse(new CodexEventParser(), "item/completed",
            """{"item":{"type":"fileChange","id":"p1","status":"completed","changes":[{"path":"/w/a.cs","kind":{"type":"add"},"diff":"+a"},{"path":"/w/b.cs","kind":{"type":"delete"},"diff":"-b"}]},"threadId":"t","turnId":"x","completedAtMs":1}""");

        events.Select(agentEvent => agentEvent.Kind)
            .Should().Equal(AgentEventKind.ToolUse, AgentEventKind.FileChange, AgentEventKind.FileChange);
        events.Skip(1).Select(agentEvent => agentEvent.FilePath).Should().Equal("/w/a.cs", "/w/b.cs");
    }

    [Fact]
    public void Parse_Should_ReturnTurnTokensAndIdle_When_TurnCompletes()
    {
        var parser = new CodexEventParser { ThreadId = ThreadId };
        Parse(parser, "thread/tokenUsage/updated", Usage(100, 20));
        Parse(parser, "turn/started", """{"threadId":"t","turn":{"id":"turn-2","items":[],"status":"inProgress"}}""");
        Parse(parser, "thread/tokenUsage/updated", Usage(350, 70));

        var events = Parse(parser, "turn/completed", """{"threadId":"t","turn":{"id":"turn-2","items":[],"status":"completed"}}""");

        events.Should().Equal(
            new AgentEvent(
                AgentEventKind.Usage,
                InputTokens: 250,
                OutputTokens: 50,
                Usage: new AgentUsage(null, 250, 0, 0, 50, ContextTokens: 1)),
            new AgentEvent(AgentEventKind.Status, Status: AgentSessionStatus.Idle, ExternalSessionId: ThreadId));
        parser.ActiveTurnId.Should().BeNull();
    }

    [Fact]
    public void Parse_Should_AddError_When_TurnFailed()
    {
        var events = Parse(new CodexEventParser(), "turn/completed",
            """{"threadId":"t","turn":{"id":"turn-1","items":[],"status":"failed","error":{"message":"Unauthorized"}}}""");

        events.Select(agentEvent => agentEvent.Kind)
            .Should().Equal(AgentEventKind.Usage, AgentEventKind.Error, AgentEventKind.Status);
        events[1].Text.Should().Be("Unauthorized");
    }

    [Fact]
    public void Parse_Should_ReturnToolUseAndRawResult_When_McpToolCallCompletes()
    {
        var events = Parse(new CodexEventParser(), "item/completed",
            """{"item":{"type":"mcpToolCall","id":"m1","server":"s","tool":"search","status":"completed","arguments":{"q":"x"},"result":{"content":[]},"error":null,"durationMs":7},"threadId":"t","turnId":"x","completedAtMs":1}""");

        events.Should().Equal(
            new AgentEvent(AgentEventKind.ToolUse, ToolName: "mcp__s__search", ToolUseId: "m1", ToolInput: """{"q":"x"}"""),
            new AgentEvent(AgentEventKind.ToolResult, Text: """{"content":[]}""", ToolUseId: "m1", IsError: false, ToolResultData: """{"durationMs":7}"""));
    }

    [Fact]
    public void Parse_Should_KeepBareToolName_When_DynamicToolCallCompletes()
    {
        var events = Parse(new CodexEventParser(), "item/completed",
            """{"item":{"type":"dynamicToolCall","id":"d1","tool":"lookup","status":"completed","arguments":{},"contentItems":[]},"threadId":"t","turnId":"x","completedAtMs":1}""");

        events[0].ToolName.Should().Be("lookup");
        events[1].ToolResultData.Should().BeNull();
    }

    [Fact]
    public void Parse_Should_ReturnQueryActionAndResults_When_WebSearchCompletes()
    {
        var events = Parse(new CodexEventParser(), "item/completed",
            """{"item":{"type":"webSearch","id":"w1","query":"codex docs","action":{"type":"search","query":"codex docs"},"results":[{"title":"Docs"}]},"threadId":"t","turnId":"x","completedAtMs":1}""");

        events.Should().Equal(
            new AgentEvent(
                AgentEventKind.ToolUse,
                ToolName: "webSearch",
                ToolUseId: "w1",
                ToolInput: """{"query":"codex docs","action":{"type":"search","query":"codex docs"}}""",
                Text: "codex docs"),
            new AgentEvent(AgentEventKind.ToolResult, Text: """[{"title":"Docs"}]""", ToolUseId: "w1"));
    }

    [Fact]
    public void Parse_Should_StillReturnIdle_When_TurnCompletedParamsAreMalformed()
    {
        var events = Parse(new CodexEventParser { ThreadId = ThreadId }, "turn/completed", """{"turn":{"status":7}}""");

        events.Should().Equal(
            new AgentEvent(AgentEventKind.Usage),
            new AgentEvent(AgentEventKind.Status, Status: AgentSessionStatus.Idle, ExternalSessionId: ThreadId));
    }

    [Fact]
    public void Parse_Should_AlternateIdleAndRunning_When_TurnsRunBackToBack()
    {
        var parser = new CodexEventParser { ThreadId = ThreadId };

        var firstStart = Parse(parser, "turn/started", """{"threadId":"t","turn":{"id":"turn-1","items":[],"status":"inProgress"}}""");
        var firstEnd = Parse(parser, "turn/completed", """{"threadId":"t","turn":{"id":"turn-1","items":[],"status":"completed"}}""");
        var secondStart = Parse(parser, "turn/started", """{"threadId":"t","turn":{"id":"turn-2","items":[],"status":"inProgress"}}""");
        var secondEnd = Parse(parser, "turn/completed", """{"threadId":"t","turn":{"id":"turn-2","items":[],"status":"completed"}}""");

        firstStart.Single().Status.Should().Be(AgentSessionStatus.Running);
        firstEnd.Last().Status.Should().Be(AgentSessionStatus.Idle);
        secondStart.Single().Status.Should().Be(AgentSessionStatus.Running);
        secondEnd.Last().Status.Should().Be(AgentSessionStatus.Idle);
        parser.ActiveTurnId.Should().BeNull();
    }

    private static string Usage(long input, long output) =>
        "{\"threadId\":\"t\",\"turnId\":\"x\",\"tokenUsage\":{\"total\":{\"inputTokens\":" + input + ",\"outputTokens\":" + output + ",\"cachedInputTokens\":0,\"reasoningOutputTokens\":0,\"totalTokens\":0},\"last\":{\"inputTokens\":1,\"outputTokens\":1,\"cachedInputTokens\":0,\"reasoningOutputTokens\":0,\"totalTokens\":0}}}";

    private static IReadOnlyList<AgentEvent> Parse(CodexEventParser parser, string method, string parameters)
    {
        using var document = JsonDocument.Parse(parameters);
        return parser.Parse(method, document.RootElement);
    }
}
