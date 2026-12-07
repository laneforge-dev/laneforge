namespace Laneforge.Core.UnitTests.Tests.Agents;

public sealed class ClaudeCodeEventParserTests
{
    private const string SessionId = "b60f3ce7-d6da-4c28-8f74-bcf6ba054d0b";

    private const string InitLine =
        """{"type":"system","subtype":"init","cwd":"/tmp/work","session_id":"b60f3ce7-d6da-4c28-8f74-bcf6ba054d0b","tools":["Bash","Edit","Write"],"model":"claude-haiku-5-5","permissionMode":"acceptEdits","apiKeySource":"none","claude_code_version":"2.1.327"}""";

    private const string HookLine =
        """{"type":"system","subtype":"hook_started","hook_id":"7fef2abb","hook_name":"SessionStart:startup","hook_event":"SessionStart","uuid":"u1","session_id":"b60f3ce7-d6da-4c28-8f74-bcf6ba054d0b"}""";

    private const string ApiRetryLine =
        """{"type":"system","subtype":"api_retry","attempt":1,"max_retries":10,"retry_delay_ms":546,"error_status":null,"error":"unknown","session_id":"b60f3ce7-d6da-4c28-8f74-bcf6ba054d0b"}""";

    private const string ApiErrorLine =
        """{"type":"assistant","message":{"id":"d800","model":"<synthetic>","role":"assistant","stop_reason":"stop_sequence","type":"message","usage":{"input_tokens":0,"output_tokens":0},"content":[{"type":"text","text":"API Error: Connection refused"}]},"parent_tool_use_id":null,"session_id":"b60f3ce7-d6da-4c28-8f74-bcf6ba054d0b","error":"server_error","is_api_error_message":true,"api_error":"connection_failed"}""";

    private const string ErrorResultLine =
        """{"duration_api_ms":0,"stop_reason":"stop_sequence","session_id":"b60f3ce7-d6da-4c28-8f74-bcf6ba054d0b","total_cost_usd":0,"usage":{"input_tokens":0,"cache_creation_input_tokens":0,"cache_read_input_tokens":0,"output_tokens":0},"modelUsage":{},"permission_denials":[],"terminal_reason":"api_error","is_error":true,"num_turns":1,"subtype":"success","api_error":"connection_failed","result":"API Error: Connection refused","type":"result","duration_ms":177439}""";

    [Fact]
    public void Parse_Should_ReturnRunningStatusWithSessionId_When_LineIsInit()
    {
        var parser = new ClaudeCodeEventParser();

        var events = parser.Parse(InitLine);

        events.Should().Equal(new AgentEvent(AgentEventKind.Status, Status: AgentSessionStatus.Running, ExternalSessionId: SessionId));
        parser.ExternalSessionId.Should().Be(SessionId);
    }

    [Theory]
    [InlineData(HookLine)]
    [InlineData("""{"type":"rate_limit_event","session_id":"x"}""")]
    [InlineData("not json")]
    [InlineData("")]
    [InlineData("[1,2]")]
    public void Parse_Should_ReturnNothing_When_LineIsUnknownOrInvalid(string line)
    {
        new ClaudeCodeEventParser().Parse(line).Should().BeEmpty();
    }

    [Fact]
    public void Parse_Should_ReturnTextAndThinking_When_AssistantMessageHasBoth()
    {
        const string line =
            """{"type":"assistant","message":{"role":"assistant","content":[{"type":"thinking","thinking":"Let me look.","signature":"s"},{"type":"text","text":"Done."}]},"session_id":"s1"}""";

        var events = new ClaudeCodeEventParser().Parse(line);

        events.Should().Equal(
            new AgentEvent(AgentEventKind.Thinking, Text: "Let me look."),
            new AgentEvent(AgentEventKind.Text, Text: "Done."));
    }

    [Theory]
    [InlineData("Write", "file_path")]
    [InlineData("Edit", "file_path")]
    [InlineData("MultiEdit", "file_path")]
    [InlineData("NotebookEdit", "notebook_path")]
    public void Parse_Should_AddFileChange_When_ToolEditsAFile(string toolName, string pathProperty)
    {
        var line =
            $$$"""{"type":"assistant","message":{"role":"assistant","content":[{"type":"tool_use","id":"toolu_1","name":"{{{toolName}}}","input":{"{{{pathProperty}}}":"/tmp/work/hello.txt"}}]},"session_id":"s1"}""";

        var events = new ClaudeCodeEventParser().Parse(line);

        events.Should().HaveCount(2);
        events[0].Should().Be(new AgentEvent(
            AgentEventKind.ToolUse,
            ToolName: toolName,
            ToolUseId: "toolu_1",
            ToolInput: $$"""{"{{pathProperty}}":"/tmp/work/hello.txt"}"""));
        events[1].Should().Be(new AgentEvent(AgentEventKind.FileChange, ToolName: toolName, ToolUseId: "toolu_1", FilePath: "/tmp/work/hello.txt"));
    }

    [Fact]
    public void Parse_Should_ReturnOnlyToolUse_When_ToolDoesNotEditFiles()
    {
        const string line =
            """{"type":"assistant","message":{"role":"assistant","content":[{"type":"tool_use","id":"toolu_2","name":"Bash","input":{"command":"ls"}}]},"session_id":"s1"}""";

        var events = new ClaudeCodeEventParser().Parse(line);

        events.Should().ContainSingle().Which.Kind.Should().Be(AgentEventKind.ToolUse);
    }

    [Fact]
    public void Parse_Should_ReturnToolResults_When_UserMessageCarriesThem()
    {
        const string line =
            """{"type":"user","message":{"role":"user","content":[{"type":"tool_result","tool_use_id":"toolu_1","content":"File created"},{"type":"tool_result","tool_use_id":"toolu_2","is_error":true,"content":[{"type":"text","text":"line one"},{"type":"text","text":"line two"}]}]},"session_id":"s1"}""";

        var events = new ClaudeCodeEventParser().Parse(line);

        events.Should().Equal(
            new AgentEvent(AgentEventKind.ToolResult, Text: "File created", ToolUseId: "toolu_1"),
            new AgentEvent(AgentEventKind.ToolResult, Text: "line one\nline two", ToolUseId: "toolu_2", IsError: true));
    }

    [Fact]
    public void Parse_Should_AttachFilteredResultData_When_UserMessageCarriesToolUseResult()
    {
        const string line =
            """{"type":"user","message":{"role":"user","content":[{"type":"tool_result","tool_use_id":"toolu_4","content":"Updated"}]},"tool_use_result":{"filePath":"/tmp/a.ts","oldString":"a","newString":"b","originalFile":"a\n","structuredPatch":[{"oldStart":1,"oldLines":1,"newStart":1,"newLines":1,"lines":["-a","+b"]}],"userModified":false,"replaceAll":false},"session_id":"s1"}""";

        var events = new ClaudeCodeEventParser().Parse(line);

        events.Should().Equal(new AgentEvent(
            AgentEventKind.ToolResult,
            Text: "Updated",
            ToolUseId: "toolu_4",
            ToolResultData: """{"filePath":"/tmp/a.ts","userModified":false,"replaceAll":false,"structuredPatch":[{"oldStart":1,"oldLines":1,"newStart":1,"newLines":1,"lines":["-a","+b"]}]}"""));
    }

    [Fact]
    public void Parse_Should_KeepReadRangeWithoutContent_When_ToolUseResultHasFile()
    {
        const string line =
            """{"type":"user","message":{"role":"user","content":[{"type":"tool_result","tool_use_id":"toolu_5","content":"1\tx"}]},"tool_use_result":{"type":"text","file":{"filePath":"/tmp/a.ts","content":"x","numLines":1,"startLine":4,"totalLines":20}},"session_id":"s1"}""";

        var events = new ClaudeCodeEventParser().Parse(line);

        events.Should().ContainSingle().Which.ToolResultData.Should()
            .Be("""{"type":"text","file":{"filePath":"/tmp/a.ts","numLines":1,"startLine":4,"totalLines":20}}""");
    }

    [Theory]
    [InlineData("\"Error: Exit code 1\"")]
    [InlineData("{\"stdout\":\"big\",\"originalFile\":\"x\"}")]
    public void Parse_Should_OmitResultData_When_ToolUseResultHasNothingToKeep(string toolUseResult)
    {
        var line =
            $$"""{"type":"user","message":{"role":"user","content":[{"type":"tool_result","tool_use_id":"toolu_6","content":"x"}]},"tool_use_result":{{toolUseResult}},"session_id":"s1"}""";

        var events = new ClaudeCodeEventParser().Parse(line);

        events.Should().ContainSingle().Which.ToolResultData.Should().BeNull();
    }

    [Fact]
    public void Parse_Should_ReturnPerTurnCostAndIdle_When_ResultsAreCumulative()
    {
        var parser = new ClaudeCodeEventParser();
        parser.Parse(InitLine);

        var first = parser.Parse(
            """{"type":"result","subtype":"success","is_error":false,"total_cost_usd":0.25,"usage":{"input_tokens":100,"output_tokens":20},"session_id":"b60f3ce7-d6da-4c28-8f74-bcf6ba054d0b"}""");
        var second = parser.Parse(
            """{"type":"result","subtype":"success","is_error":false,"total_cost_usd":0.75,"usage":{"input_tokens":50,"output_tokens":10},"session_id":"b60f3ce7-d6da-4c28-8f74-bcf6ba054d0b"}""");

        first.Should().Equal(
            new AgentEvent(
                AgentEventKind.Usage,
                CostUsd: 0.25,
                TotalCostUsd: 0.25,
                InputTokens: 100,
                OutputTokens: 20,
                Usage: new AgentUsage("claude-haiku-5-5", 100, 0, 0, 20),
                CostSource: CostSource.Reported),
            new AgentEvent(AgentEventKind.Status, Status: AgentSessionStatus.Idle, ExternalSessionId: SessionId));
        second[0].CostUsd.Should().Be(0.5);
    }

    [Fact]
    public void Parse_Should_SkipUnknownBlocks_When_AssistantMessageHasThem()
    {
        const string line =
            """{"type":"assistant","message":{"role":"assistant","content":[{"type":"server_tool_use","id":"s1","name":"web_search","input":{}},{"type":"redacted_thinking","data":"x"},{"text":"no type"},{"type":"text","text":"Done."}]},"session_id":"s1"}""";

        var events = new ClaudeCodeEventParser().Parse(line);

        events.Should().Equal(new AgentEvent(AgentEventKind.Text, Text: "Done."));
    }

    [Fact]
    public void Parse_Should_JoinOnlyTextParts_When_ToolResultHasImages()
    {
        const string line =
            """{"type":"user","message":{"role":"user","content":[{"type":"tool_result","tool_use_id":"toolu_3","content":[{"type":"image","source":{"type":"base64","data":"AA"}},{"type":"text","text":"caption"}]}]},"session_id":"s1"}""";

        var events = new ClaudeCodeEventParser().Parse(line);

        events.Should().Equal(new AgentEvent(AgentEventKind.ToolResult, Text: "caption", ToolUseId: "toolu_3"));
    }

    [Fact]
    public void Parse_Should_NotAddFileChange_When_EditInputHasNoPath()
    {
        const string line =
            """{"type":"assistant","message":{"role":"assistant","content":[{"type":"tool_use","id":"toolu_4","name":"Edit","input":{"old_string":"a"}}]},"session_id":"s1"}""";

        var events = new ClaudeCodeEventParser().Parse(line);

        events.Should().ContainSingle().Which.ToolInput.Should().Be("""{"old_string":"a"}""");
    }

    [Fact]
    public void Parse_Should_KeepSessionId_When_MessageTypeIsUnknown()
    {
        var parser = new ClaudeCodeEventParser();

        parser.Parse("""{"type":"stream_event","event":{},"session_id":"s9"}""").Should().BeEmpty();

        parser.ExternalSessionId.Should().Be("s9");
    }

    [Fact]
    public void Parse_Should_ReturnNothing_When_KnownFieldHasWrongType()
    {
        new ClaudeCodeEventParser()
            .Parse("""{"type":"assistant","message":{"content":[{"type":"text","text":5}]},"session_id":"s1"}""")
            .Should().BeEmpty();
    }

    [Fact]
    public void Parse_Should_ReturnOneError_When_ApiCallFailed()
    {
        var parser = new ClaudeCodeEventParser();

        var assistant = parser.Parse(ApiErrorLine);
        var result = parser.Parse(ErrorResultLine);

        assistant.Should().Equal(new AgentEvent(AgentEventKind.Error, Text: "API Error: Connection refused", IsError: true));
        result.Select(agentEvent => agentEvent.Kind).Should().Equal(AgentEventKind.Usage, AgentEventKind.Status);
        result[1].Status.Should().Be(AgentSessionStatus.Idle);
    }

    [Fact]
    public void Parse_Should_ReturnResultError_When_ItDiffersFromTheApiError()
    {
        var parser = new ClaudeCodeEventParser();

        parser.Parse(ApiErrorLine);
        var result = parser.Parse(ErrorResultLine.Replace("\"result\":\"API Error: Connection refused\"", "\"result\":\"Turn aborted\"", StringComparison.Ordinal));

        result.Select(agentEvent => agentEvent.Kind)
            .Should().Equal(AgentEventKind.Usage, AgentEventKind.Error, AgentEventKind.Status);
        result[1].Text.Should().Be("Turn aborted");
    }

    [Fact]
    public void Parse_Should_ReturnRetry_When_ApiCallIsRetried()
    {
        new ClaudeCodeEventParser().Parse(ApiRetryLine)
            .Should().Equal(new AgentEvent(AgentEventKind.Retry, Text: "The API call failed. Retrying, attempt 1 of 10."));
    }

    [Fact]
    public void Parse_Should_NameTheHttpStatus_When_RetryHasOne()
    {
        const string line =
            """{"type":"system","subtype":"api_retry","attempt":3,"max_retries":10,"retry_delay_ms":2000,"error_status":529,"error":"overloaded_error","session_id":"s1"}""";

        new ClaudeCodeEventParser().Parse(line)
            .Should().Equal(new AgentEvent(AgentEventKind.Retry, Text: "The API call failed (HTTP 529). Retrying, attempt 3 of 10."));
    }

    [Fact]
    public void Parse_Should_ReturnTextUsageAndIdle_When_ReplayingRealSuccessfulTurn()
    {
        var events = Replay("stream-success.jsonl");

        events.Select(agentEvent => agentEvent.Kind).Should().Equal(
            AgentEventKind.Status, AgentEventKind.Text, AgentEventKind.Usage, AgentEventKind.Status);
        events[0].Status.Should().Be(AgentSessionStatus.Running);
        events[0].ExternalSessionId.Should().Be("bbdeba27-51be-4171-8814-69c526c9c67b");
        events[1].Text.Should().Be("Hi! What can I help you with today?");
        events[2].CostUsd.Should().BeApproximately(0.00435464, 1e-9);
        events[2].OutputTokens.Should().Be(14);
        events[3].Status.Should().Be(AgentSessionStatus.Idle);
    }

    [Fact]
    public void Parse_Should_ReturnRetriesThenOneError_When_ReplayingRealApiGiveUp()
    {
        var events = Replay("stream-api-give-up.jsonl");

        events.Select(agentEvent => agentEvent.Kind).Should().Equal(
            AgentEventKind.Status,
            AgentEventKind.Retry,
            AgentEventKind.Retry,
            AgentEventKind.Error,
            AgentEventKind.Usage,
            AgentEventKind.Status);
        events[2].Text.Should().Be("The API call failed. Retrying, attempt 2 of 2.");
        events[3].Text.Should().StartWith("API Error: Connection refused");
        events[3].IsError.Should().BeTrue();
        events[5].Status.Should().Be(AgentSessionStatus.Idle);
    }

    [Theory]
    [InlineData("\"queued_turn_count\":0,")]
    [InlineData("\"queued_turn_count\":1,")]
    [InlineData("")]
    public void Parse_Should_ReturnIdle_When_ResultArrivesWithAnyQueuedTurnCount(string queuedField)
    {
        var parser = new ClaudeCodeEventParser();
        parser.Parse(InitLine);
        var line = "{\"type\":\"result\",\"subtype\":\"success\",\"is_error\":false," + queuedField + "\"total_cost_usd\":0.25,\"session_id\":\"" + SessionId + "\"}";

        var events = parser.Parse(line);

        events.Select(agentEvent => agentEvent.Kind).Should().Contain(AgentEventKind.Usage);
        events.Last().Status.Should().Be(AgentSessionStatus.Idle);
    }

    [Fact]
    public void Parse_Should_AlternateRunningAndIdle_When_ReplayingRealQueuedTurn()
    {
        var events = Replay("stream-queued.jsonl");

        StatusSequence(events).Should().Equal(
            AgentSessionStatus.Running, AgentSessionStatus.Idle, AgentSessionStatus.Running, AgentSessionStatus.Idle);
        events.Count(agentEvent => agentEvent.Kind == AgentEventKind.Usage).Should().Be(2);
        events.Should().NotContain(agentEvent => agentEvent.Kind == AgentEventKind.Error);
    }

    [Fact]
    public void Parse_Should_AlternateRunningAndIdleWithoutError_When_ReplayingRealInterruptedTurnAfterInterrupt()
    {
        var events = Replay("stream-queued-interrupt.jsonl", interruptRequested: true);

        StatusSequence(events).Should().Equal(
            AgentSessionStatus.Running, AgentSessionStatus.Idle, AgentSessionStatus.Running, AgentSessionStatus.Idle);
        events.Should().NotContain(agentEvent => agentEvent.Kind == AgentEventKind.Error);
    }

    [Fact]
    public void Parse_Should_ReportErrorOnInterruptedResult_When_NoInterruptWasRequested()
    {
        var events = Replay("stream-queued-interrupt.jsonl");

        StatusSequence(events).Should().Equal(
            AgentSessionStatus.Running, AgentSessionStatus.Idle, AgentSessionStatus.Running, AgentSessionStatus.Idle);
        events.Count(agentEvent => agentEvent.Kind == AgentEventKind.Error).Should().Be(1);
    }

    private static AgentSessionStatus?[] StatusSequence(List<AgentEvent> events) =>
        [.. events.Where(agentEvent => agentEvent.Kind == AgentEventKind.Status).Select(agentEvent => agentEvent.Status)];

    private static List<AgentEvent> Replay(string fixture, bool interruptRequested = false)
    {
        var parser = new ClaudeCodeEventParser { InterruptRequested = interruptRequested };
        var path = Path.Combine(AppContext.BaseDirectory, "Fixtures", "ClaudeCode", fixture);
        return [.. File.ReadLines(path).SelectMany(parser.Parse)];
    }
}
