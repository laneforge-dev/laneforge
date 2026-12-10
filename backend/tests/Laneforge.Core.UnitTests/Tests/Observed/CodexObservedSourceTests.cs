using Laneforge.Core.Agents.Observed;
using Laneforge.Core.Agents.Observed.Models;
using Laneforge.Core.Agents.Observed.Options;
using Microsoft.Extensions.Options;

namespace Laneforge.Core.UnitTests.Tests.Observed;

public sealed class CodexObservedSourceTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "laneforge-tests", Guid.NewGuid().ToString("N"), "sessions");
    private readonly CodexObservedSource _source;

    public CodexObservedSourceTests() =>
        _source = new CodexObservedSource(Options.Create(new ObservedSessionsOptions { CodexSessionsPath = _root }));

    [Fact]
    public void Parse_Should_ReadSessionMetaMessagesAndFileChanges_When_RolloutHasATurn()
    {
        string[] lines =
        [
            """{"timestamp":"2026-11-22T15:20:37Z","type":"session_meta","ordinal":0,"payload":{"id":"01a203d8-4e87-7331-a695-dd4c9ebeae24","cwd":"/repo/codex-lane","cli_version":"0.171.0","originator":"codex_exec","source":"exec"}}""",
            """{"timestamp":"t","type":"event_msg","ordinal":1,"payload":{"type":"task_started","turn_id":"turn-1"}}""",
            """{"timestamp":"t","type":"response_item","ordinal":2,"payload":{"type":"message","role":"user","content":[{"type":"input_text","text":"<environment_context>cwd</environment_context>"}]}}""",
            """{"timestamp":"t","type":"response_item","ordinal":3,"payload":{"type":"message","role":"user","content":[{"type":"input_text","text":"Add a README"}]}}""",
            """{"timestamp":"t","type":"response_item","ordinal":4,"payload":{"type":"message","role":"developer","content":[{"type":"input_text","text":"system rules"}]}}""",
            """{"timestamp":"t","type":"event_msg","ordinal":5,"payload":{"type":"item_completed","thread_id":"x","turn_id":"turn-1","item":{"type":"fileChange","id":"p1","status":"completed","changes":[{"path":"/repo/codex-lane/README.md","kind":{"type":"add"},"diff":"+hi"}]}}}""",
            """{"timestamp":"t","type":"event_msg","ordinal":6,"payload":{"type":"item_completed","thread_id":"x","turn_id":"turn-1","item":{"type":"agentMessage","id":"m1","text":"duplicate of the message below"}}}""",
            """{"timestamp":"t","type":"response_item","ordinal":7,"payload":{"type":"message","role":"assistant","content":[{"type":"output_text","text":"Added the README."}]}}""",
            """{"timestamp":"t","type":"event_msg","ordinal":8,"payload":{"type":"task_complete","turn_id":"turn-1"}}"""
        ];

        var chunk = _source.Parse(lines);

        chunk.ExternalSessionId.Should().Be("01a203d8-4e87-7331-a695-dd4c9ebeae24");
        chunk.Cwd.Should().Be("/repo/codex-lane");
        chunk.Title.Should().BeNull();
        chunk.TotalCostUsd.Should().BeNull();
        chunk.Events.Select(agentEvent => (agentEvent.Kind, agentEvent.Text ?? agentEvent.FilePath)).Should().Equal(
            (AgentEventKind.Prompt, "Add a README"),
            (AgentEventKind.ToolUse, (string?)null),
            (AgentEventKind.FileChange, "/repo/codex-lane/README.md"),
            (AgentEventKind.Text, "Added the README."));
        chunk.TurnCompleted.Should().BeTrue();
    }

    [Fact]
    public void Parse_Should_ReportOpenTurn_When_PromptFollowsTaskComplete()
    {
        string[] lines =
        [
            """{"timestamp":"t","type":"response_item","ordinal":1,"payload":{"type":"message","role":"assistant","content":[{"type":"output_text","text":"Done."}]}}""",
            """{"timestamp":"t","type":"event_msg","ordinal":2,"payload":{"type":"task_complete","turn_id":"turn-1"}}""",
            """{"timestamp":"t","type":"response_item","ordinal":3,"payload":{"type":"message","role":"user","content":[{"type":"input_text","text":"Next task"}]}}"""
        ];

        var chunk = _source.Parse(lines);

        chunk.TurnCompleted.Should().BeFalse();
    }

    [Fact]
    public void Parse_Should_OpenAndEndTurn_When_RolloutHasTaskStartedAndTaskComplete()
    {
        string[] lines =
        [
            """{"timestamp":"2026-12-10T15:33:03.000Z","ordinal":1,"type":"event_msg","payload":{"type":"task_started","turn_attribution":{"turn_id":"turn-1","turn_trigger":"exec","parent_turn_id":null,"root_turn_id":"turn-1"},"turn_id":"turn-1","root_turn_id":"turn-1","started_at":1796916783,"model_context_window":258400,"collaboration_mode_kind":"default"}}""",
            """{"timestamp":"2026-12-10T15:33:05.000Z","ordinal":11,"type":"response_item","payload":{"type":"message","id":"msg_1","role":"user","content":[{"type":"input_text","text":"Run the shell command 'echo probe' and then reply with OK."}]}}""",
            """{"timestamp":"2026-12-10T15:33:07.000Z","ordinal":15,"type":"response_item","payload":{"type":"custom_tool_call","id":"ctc_1","status":"completed","call_id":"call_1","name":"exec","input":"const r = await tools.exec_command({\"cmd\":\"echo probe\"});"}}""",
            """{"timestamp":"2026-12-10T15:33:08.000Z","ordinal":17,"type":"response_item","payload":{"type":"custom_tool_call_output","call_id":"call_1","output":"probe"}}""",
            """{"timestamp":"2026-12-10T15:33:09.000Z","ordinal":19,"type":"response_item","payload":{"type":"message","id":"msg_2","role":"assistant","content":[{"type":"output_text","text":"OK"}]}}""",
            """{"timestamp":"2026-12-10T15:33:09.100Z","ordinal":21,"type":"event_msg","payload":{"type":"task_complete","turn_id":"turn-1","last_agent_message":"OK"}}"""
        ];

        _source.Parse(lines[..1]).TurnPhase.Should().Be(ObservedTurnPhase.Open);
        _source.Parse(lines[..5]).TurnPhase.Should().Be(ObservedTurnPhase.Open);
        _source.Parse(lines).TurnPhase.Should().Be(ObservedTurnPhase.Ended);
        _source.Parse(lines[5..]).TurnPhase.Should().Be(ObservedTurnPhase.Ended);
    }

    [Fact]
    public void Parse_Should_EndTurn_When_RolloutHasTurnAborted()
    {
        string[] lines =
        [
            """{"timestamp":"2026-12-10T15:33:40.602Z","ordinal":1,"type":"event_msg","payload":{"type":"task_started","turn_id":"turn-1","root_turn_id":"turn-1","started_at":1796916820,"model_context_window":258400,"collaboration_mode_kind":"default"}}""",
            """{"timestamp":"2026-12-10T15:33:42.535Z","ordinal":11,"type":"response_item","payload":{"type":"message","id":"msg_1","role":"user","content":[{"type":"input_text","text":"Run the shell command Start-Sleep -Seconds 90 and then reply with OK."}]}}""",
            """{"timestamp":"2026-12-10T15:33:44.853Z","ordinal":15,"type":"response_item","payload":{"type":"custom_tool_call","id":"ctc_1","status":"completed","call_id":"call_1","name":"exec","input":"const r = await tools.exec_command({\"cmd\":\"Start-Sleep -Seconds 90\"});"}}""",
            """{"timestamp":"2026-12-10T15:34:08.540Z","ordinal":19,"type":"response_item","payload":{"type":"message","id":"msg_2","role":"user","content":[{"type":"input_text","text":"<turn_aborted>\nThe user interrupted the previous turn on purpose.\n</turn_aborted>"}]}}""",
            """{"timestamp":"2026-12-10T15:34:08.550Z","ordinal":20,"type":"event_msg","payload":{"type":"turn_aborted","root_turn_id":"turn-1","turn_id":"turn-1","reason":"interrupted","started_at":1796916820,"completed_at":1796916848,"duration_ms":27955}}""",
            """{"timestamp":"2026-12-10T15:34:08.624Z","ordinal":21,"type":"event_msg","payload":{"type":"item_completed","thread_id":"thread-1","turn_id":"turn-1","item":{"type":"commandExecution","id":"exec-1","command":"Start-Sleep -Seconds 90","cwd":"C:\\ws","status":"failed","aggregatedOutput":"","exitCode":-1}}}"""
        ];

        var chunk = _source.Parse(lines);

        _source.Parse(lines[..3]).TurnPhase.Should().Be(ObservedTurnPhase.Open);
        chunk.TurnPhase.Should().Be(ObservedTurnPhase.Ended);
        chunk.TurnCompleted.Should().BeFalse();
    }

    [Fact]
    public void Parse_Should_ReportOpenTurnPhase_When_PromptFollowsTaskComplete()
    {
        string[] lines =
        [
            """{"timestamp":"t","type":"event_msg","ordinal":1,"payload":{"type":"task_complete","turn_id":"turn-1"}}""",
            """{"timestamp":"t","type":"response_item","ordinal":2,"payload":{"type":"message","role":"user","content":[{"type":"input_text","text":"Next task"}]}}"""
        ];

        _source.Parse(lines).TurnPhase.Should().Be(ObservedTurnPhase.Open);
    }

    [Fact]
    public void Parse_Should_ReturnNoSession_When_RolloutIsAGuardianReview()
    {
        string[] lines =
        [
            """{"timestamp":"t","type":"session_meta","ordinal":0,"payload":{"id":"review-1","cwd":"/repo","thread_source":"guardian_review"}}""",
            """{"timestamp":"t","type":"response_item","ordinal":1,"payload":{"type":"message","role":"user","content":[{"type":"input_text","text":"Review this action"}]}}"""
        ];

        var chunk = _source.Parse(lines);

        chunk.ExternalSessionId.Should().BeNull();
    }

    [Fact]
    public void Parse_Should_SkipUnknownPayloads_When_RolloutHasNewerTypes()
    {
        string[] lines =
        [
            """{"timestamp":"t","type":"world_state","payload":{"full":true,"state":{}}}""",
            """{"timestamp":"t","type":"turn_context","payload":{"cwd":"/repo/next","model":"m"}}""",
            """{"timestamp":"t","type":"response_item","payload":{"type":"additional_tools","id":"a","role":"developer","tools":[]}}""",
            """{"timestamp":"t","type":"response_item","payload":{"type":"message","role":"assistant","content":[{"type":"output_text","text":""},{"type":"output_text","text":"Hi"}],"internal_chat_message_metadata_passthrough":{}}}""",
            """{"timestamp":"t","type":"event_msg","payload":{"type":"thread_settings_applied","thread_id":"x"}}""",
            """{"timestamp":"t","type":"event_msg","payload":{"type":"item_completed","item":{"type":"commandExecution","id":"c1","command":"ls","status":"completed","exitCode":0,"aggregatedOutput":"a"}}}""",
            "{broken"
        ];

        var chunk = _source.Parse(lines);

        chunk.Cwd.Should().Be("/repo/next");
        chunk.Events.Select(agentEvent => agentEvent.Kind).Should().Equal(
            AgentEventKind.Text,
            AgentEventKind.ToolUse,
            AgentEventKind.ToolResult);
        chunk.Events[0].Text.Should().Be("Hi");
    }

    [Fact]
    public void Parse_Should_MapShellCommandAndOutput_When_RolloutHasFunctionCall()
    {
        string[] lines =
        [
            """{"timestamp":"t","type":"response_item","payload":{"type":"function_call","name":"shell_command","arguments":"{\"command\":\"dotnet test\",\"workdir\":\"C:\\\\repo\",\"timeout_ms\":120000}","call_id":"call_1"}}""",
            """{"timestamp":"t","type":"response_item","payload":{"type":"function_call_output","call_id":"call_1","output":"Exit code: 1\nWall time: 2.5 seconds\nOutput:\n1 failed"}}"""
        ];

        var events = _source.Parse(lines).Events;

        events.Should().Equal(
            new AgentEvent(AgentEventKind.ToolUse, ToolName: "commandExecution", ToolUseId: "call_1", ToolInput: """{"command":"dotnet test","cwd":"C:\\repo"}"""),
            new AgentEvent(
                AgentEventKind.ToolResult,
                Text: "1 failed",
                ToolUseId: "call_1",
                IsError: true,
                ToolResultData: """{"exitCode":1,"durationMs":2500}"""));
    }

    [Fact]
    public void Parse_Should_MapApplyPatchAndItsDiff_When_RolloutHasPatchApplyEnd()
    {
        string[] lines =
        [
            """{"timestamp":"t","type":"response_item","payload":{"type":"custom_tool_call","status":"completed","call_id":"call_2","name":"apply_patch","input":"*** Begin Patch\n*** Add File: a.txt\n+hi\n*** End Patch"}}""",
            """{"timestamp":"t","type":"event_msg","payload":{"type":"patch_apply_end","call_id":"call_2","stdout":"Success.","stderr":"","success":true,"changes":{"/repo/a.txt":{"type":"add","content":"hi\n"},"/repo/b.txt":{"type":"update","unified_diff":"@@ -1 +1 @@\n-a\n+b\n","move_path":null}},"status":"completed"}}""",
            """{"timestamp":"t","type":"response_item","payload":{"type":"custom_tool_call_output","call_id":"call_2","output":"Exit code: 0\nWall time: 0.1 seconds\nOutput:\nSuccess."}}"""
        ];

        var events = _source.Parse(lines).Events;

        events.Select(agentEvent => (agentEvent.Kind, agentEvent.ToolName, agentEvent.FilePath)).Should().Equal(
            (AgentEventKind.ToolUse, "apply_patch", (string?)null),
            (AgentEventKind.ToolUse, "fileChange", null),
            (AgentEventKind.FileChange, "fileChange", "/repo/a.txt"),
            (AgentEventKind.FileChange, "fileChange", "/repo/b.txt"),
            (AgentEventKind.ToolResult, null, null));
        events.Should().OnlyContain(agentEvent => agentEvent.ToolUseId == "call_2");
        events[0].ToolInput.Should().Be("""{"patch":"*** Begin Patch\n*** Add File: a.txt\n+hi\n*** End Patch"}""");
        events[1].ToolInput.Should().Be(
            """[{"path":"/repo/a.txt","kind":{"type":"add"},"diff":"hi\n"},{"path":"/repo/b.txt","kind":{"type":"update"},"diff":"@@ -1 +1 @@\n-a\n+b\n"}]""");
        events[4].IsError.Should().BeFalse();
    }

    [Theory]
    [InlineData("apply_patch verification failed: no match", true)]
    [InlineData("Wall time: 0.2 seconds\naborted by user", true)]
    [InlineData("Script running with cell ID 4\nWall time 11.0 seconds\nOutput:\n", false)]
    public void Parse_Should_FlagFailedOutputs_When_OutputReportsAFailure(string output, bool isError)
    {
        var line = $$$"""{"timestamp":"t","type":"response_item","payload":{"type":"custom_tool_call_output","call_id":"call_3","output":{{{System.Text.Json.JsonSerializer.Serialize(output)}}}}}""";

        var events = _source.Parse([line]).Events;

        events.Should().ContainSingle().Which.IsError.Should().Be(isError);
    }

    [Fact]
    public void Parse_Should_JoinTextParts_When_OutputIsContentArray()
    {
        string[] lines =
        [
            """{"timestamp":"t","type":"response_item","payload":{"type":"custom_tool_call","call_id":"call_4","name":"exec","input":"await tools.shell_command({command:'ls'})"}}""",
            """{"timestamp":"t","type":"response_item","payload":{"type":"custom_tool_call_output","call_id":"call_4","output":[{"type":"input_text","text":"a"},{"type":"input_image","image_url":"x"},{"type":"input_text","text":"b"}]}}"""
        ];

        var events = _source.Parse(lines).Events;

        events[0].Should().Be(new AgentEvent(AgentEventKind.ToolUse, ToolName: "exec", ToolUseId: "call_4", ToolInput: """{"code":"await tools.shell_command({command:'ls'})"}"""));
        events[1].Text.Should().Be("a\nb");
    }

    [Fact]
    public void Parse_Should_MapWebSearchAndMcpCalls_When_RolloutHasEndEvents()
    {
        string[] lines =
        [
            """{"timestamp":"t","type":"response_item","payload":{"type":"function_call","name":"run","namespace":"web","arguments":"{\"search_query\":[{\"q\":\"x\"}]}","call_id":"call_5"}}""",
            """{"timestamp":"t","type":"event_msg","payload":{"type":"web_search_end","call_id":"call_5","query":"x","action":{"type":"search","query":"x"},"results":[{"title":"X"}]}}""",
            """{"timestamp":"t","type":"event_msg","payload":{"type":"mcp_tool_call_end","call_id":"exec-1","invocation":{"server":"github","tool":"search","arguments":{"q":"y"}},"duration":{"secs":1,"nanos":500000000},"result":{"Ok":{"content":[],"isError":true}}}}"""
        ];

        var events = _source.Parse(lines).Events;

        events.Should().Equal(
            new AgentEvent(AgentEventKind.ToolUse, ToolName: "web.run", ToolUseId: "call_5", ToolInput: """{"search_query":[{"q":"x"}]}"""),
            new AgentEvent(
                AgentEventKind.ToolUse,
                ToolName: "webSearch",
                ToolUseId: "call_5",
                ToolInput: """{"query":"x","action":{"type":"search","query":"x"}}""",
                Text: "x"),
            new AgentEvent(AgentEventKind.ToolResult, Text: """[{"title":"X"}]""", ToolUseId: "call_5"),
            new AgentEvent(AgentEventKind.ToolUse, ToolName: "mcp__github__search", ToolUseId: "exec-1", ToolInput: """{"q":"y"}"""),
            new AgentEvent(
                AgentEventKind.ToolResult,
                Text: """{"content":[],"isError":true}""",
                ToolUseId: "exec-1",
                IsError: true,
                ToolResultData: """{"durationMs":1500}"""));
    }

    [Fact]
    public void FindLogFiles_Should_FindRolloutsInDateFolders_When_TheyAreRecent()
    {
        var folder = Path.Combine(_root, "2026", "11", "22");
        Directory.CreateDirectory(folder);
        var rollout = Path.Combine(folder, "rollout-2026-11-22T16-20-37-abc.jsonl");
        File.WriteAllText(rollout, "{}\n");
        File.WriteAllText(Path.Combine(folder, "notes.jsonl"), "{}\n");

        _source.FindLogFiles(DateTimeOffset.UtcNow.AddDays(-1)).Should().Equal(rollout);
    }

    public void Dispose()
    {
        var parent = Path.GetDirectoryName(_root)!;
        if (Directory.Exists(parent))
        {
            Directory.Delete(parent, recursive: true);
        }
    }
}
