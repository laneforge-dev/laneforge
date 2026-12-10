using Laneforge.Core.Agents.Observed;
using Laneforge.Core.Agents.Observed.Models;
using Laneforge.Core.Agents.Observed.Options;
using Microsoft.Extensions.Options;

namespace Laneforge.Core.UnitTests.Tests.Observed;

public sealed class ClaudeCodeObservedSourceTests : IDisposable
{
    private const string Session = "11111111-2222-3333-4444-555555555555";

    private readonly string _root = Path.Combine(Path.GetTempPath(), "laneforge-tests", Guid.NewGuid().ToString("N"), "projects");
    private readonly ClaudeCodeObservedSource _source;

    public ClaudeCodeObservedSourceTests() =>
        _source = new ClaudeCodeObservedSource(Options.Create(new ObservedSessionsOptions { ClaudeProjectsPath = _root }));

    [Fact]
    public void Parse_Should_ReadSessionMetadataAndEvents_When_LogHasConversation()
    {
        string[] lines =
        [
            """{"type":"queue-operation","operation":"enqueue","sessionId":"11111111-2222-3333-4444-555555555555"}""",
            """{"type":"user","cwd":"/repo/worktree","gitBranch":"lf/a","sessionId":"11111111-2222-3333-4444-555555555555","isSidechain":false,"message":{"role":"user","content":"Fix the login bug"},"timestamp":"2026-11-22T10:00:00Z"}""",
            """{"type":"user","cwd":"/repo/worktree","sessionId":"11111111-2222-3333-4444-555555555555","isMeta":true,"message":{"role":"user","content":"meta text"}}""",
            """{"type":"user","cwd":"/repo/worktree","sessionId":"11111111-2222-3333-4444-555555555555","message":{"role":"user","content":"<command-name>/clear</command-name>"}}""",
            """{"type":"assistant","cwd":"/repo/worktree","sessionId":"11111111-2222-3333-4444-555555555555","message":{"role":"assistant","content":[{"type":"text","text":"Looking."},{"type":"tool_use","id":"toolu_1","name":"Edit","input":{"file_path":"/repo/worktree/src/Login.cs","old_string":"a","new_string":"b"}}]}}""",
            """{"type":"user","cwd":"/repo/worktree","sessionId":"11111111-2222-3333-4444-555555555555","message":{"role":"user","content":[{"type":"tool_result","tool_use_id":"toolu_1","content":"Edited"}]},"toolUseResult":{"filePath":"/repo/worktree/src/Login.cs","originalFile":"a","structuredPatch":[{"oldStart":3,"oldLines":1,"newStart":3,"newLines":1,"lines":["-a","+b"]}]}}""",
            """{"type":"assistant","isSidechain":true,"sessionId":"11111111-2222-3333-4444-555555555555","message":{"role":"assistant","content":[{"type":"text","text":"subagent text"}]}}""",
            """{"type":"agent-name","agentName":"login fixer","sessionId":"11111111-2222-3333-4444-555555555555"}""",
            """{"type":"custom-title","customTitle":"Login bug","sessionId":"11111111-2222-3333-4444-555555555555"}""",
            """{"type":"cost-state","totalCostUSD":0.42,"sessionId":"11111111-2222-3333-4444-555555555555"}""",
            "not json"
        ];

        var chunk = _source.Parse(lines);

        chunk.ExternalSessionId.Should().Be(Session);
        chunk.Cwd.Should().Be("/repo/worktree");
        chunk.Title.Should().Be("Login bug");
        chunk.TotalCostUsd.Should().Be(0.42);
        chunk.Events.Select(agentEvent => agentEvent.Kind).Should().Equal(
            AgentEventKind.Prompt,
            AgentEventKind.Text,
            AgentEventKind.ToolUse,
            AgentEventKind.FileChange,
            AgentEventKind.ToolResult);
        chunk.Events[0].Text.Should().Be("Fix the login bug");
        chunk.Events[3].FilePath.Should().Be("/repo/worktree/src/Login.cs");
        chunk.Events[4].ToolResultData.Should().Be(
            """{"filePath":"/repo/worktree/src/Login.cs","structuredPatch":[{"oldStart":3,"oldLines":1,"newStart":3,"newLines":1,"lines":["-a","+b"]}]}""");
    }

    [Fact]
    public void Parse_Should_SkipUnknownEntries_When_LogHasInternalTypes()
    {
        string[] lines =
        [
            """{"parentUuid":null,"type":"attachment","attachment":{"type":"file"},"sessionId":"s","cwd":"/a"}""",
            """{"type":"file-history-snapshot","messageId":"m","snapshot":{}}""",
            """{"type":"system","subtype":"stop_hook_summary","sessionId":"s","cwd":"/b"}""",
            """{"parentUuid":"p","isSidechain":false,"cwd":"/b","sessionId":"s","message":{"role":"user","content":[{"type":"image","source":{}},{"type":"text","text":"Ship it"}]},"type":"user"}"""
        ];

        var chunk = _source.Parse(lines);

        chunk.ExternalSessionId.Should().Be("s");
        chunk.Cwd.Should().Be("/b");
        chunk.Events.Should().Equal(new AgentEvent(AgentEventKind.Prompt, Text: "Ship it"));
    }

    [Theory]
    [InlineData("end_turn", false, true)]
    [InlineData("tool_use", false, false)]
    [InlineData("end_turn", true, false)]
    public void Parse_Should_ReportTurnCompletion_When_LastAssistantStops(string stopReason, bool promptAfter, bool completed)
    {
        List<string> lines =
        [
            """{"type":"user","sessionId":"s","message":{"role":"user","content":"Fix it"}}""",
            $$$"""{"type":"assistant","sessionId":"s","message":{"role":"assistant","content":[{"type":"text","text":"Done"}],"stop_reason":"{{{stopReason}}}"}}"""
        ];
        if (promptAfter)
        {
            lines.Add("""{"type":"user","sessionId":"s","message":{"role":"user","content":"Next"}}""");
        }

        var chunk = _source.Parse(lines);

        chunk.TurnCompleted.Should().Be(completed);
    }

    [Fact]
    public void Parse_Should_KeepTurnCompleted_When_ToolResultFollowsWithoutPrompt()
    {
        string[] lines =
        [
            """{"type":"assistant","sessionId":"s","message":{"role":"assistant","content":[{"type":"text","text":"Done"}],"stop_reason":"end_turn"}}""",
            """{"type":"user","sessionId":"s","isMeta":true,"message":{"role":"user","content":"<local-command-stdout>ok</local-command-stdout>"}}"""
        ];

        var chunk = _source.Parse(lines);

        chunk.TurnCompleted.Should().BeTrue();
    }

    [Fact]
    public void Parse_Should_EndTurn_When_AssistantStopsWithEndTurn()
    {
        string[] lines =
        [
            """{"type":"user","isSidechain":false,"sessionId":"s","message":{"role":"user","content":"Run the shell command 'echo probe' and then reply with OK."},"timestamp":"2026-12-10T15:32:20.000Z"}""",
            """{"type":"assistant","isSidechain":false,"sessionId":"s","message":{"model":"claude-opus-5-5","id":"msg_1","type":"message","role":"assistant","content":[{"type":"tool_use","id":"toolu_1","name":"Bash","input":{"command":"echo probe"}}],"stop_reason":"tool_use","usage":{"input_tokens":3,"output_tokens":20}},"timestamp":"2026-12-10T15:32:22.000Z"}""",
            """{"type":"user","isSidechain":false,"sessionId":"s","message":{"role":"user","content":[{"tool_use_id":"toolu_1","type":"tool_result","content":"probe","is_error":false}]},"timestamp":"2026-12-10T15:32:23.000Z"}""",
            """{"type":"assistant","isSidechain":false,"sessionId":"s","message":{"model":"claude-opus-5-5","id":"msg_2","type":"message","role":"assistant","content":[{"type":"text","text":"OK."}],"stop_reason":"end_turn","usage":{"input_tokens":3,"output_tokens":5}},"timestamp":"2026-12-10T15:32:25.000Z"}""",
            """{"type":"system","subtype":"stop_hook_summary","isSidechain":false,"sessionId":"s","timestamp":"2026-12-10T15:32:26.000Z"}"""
        ];

        _source.Parse(lines).TurnPhase.Should().Be(ObservedTurnPhase.Ended);
        _source.Parse(lines[..3]).TurnPhase.Should().Be(ObservedTurnPhase.Open);
    }

    [Fact]
    public void Parse_Should_EndTurnWithoutPrompt_When_UserInterruptsTheTurn()
    {
        string[] lines =
        [
            """{"type":"user","isSidechain":false,"sessionId":"s","message":{"role":"user","content":"No tools. Write the numbers from 1 to 3000 spelled out in English words, one per line."},"timestamp":"2026-12-10T15:36:40.000Z"}""",
            """{"type":"assistant","isSidechain":false,"sessionId":"s","message":{"model":"claude-opus-5-5","id":"msg_1","type":"message","role":"assistant","content":[{"type":"text","text":"one\ntwo\nthree"}],"stop_reason":null,"usage":{"input_tokens":3,"output_tokens":900}},"timestamp":"2026-12-10T15:37:03.000Z"}""",
            """{"type":"user","isSidechain":false,"promptId":"p","message":{"role":"user","content":[{"type":"text","text":"[Request interrupted by user]"}]},"rowSource":"harness","timestamp":"2026-12-10T15:37:03.992Z","interruptedMessageId":"msg_1","sessionId":"s"}"""
        ];

        var chunk = _source.Parse(lines);

        _source.Parse(lines[..2]).TurnPhase.Should().Be(ObservedTurnPhase.Open);
        chunk.TurnPhase.Should().Be(ObservedTurnPhase.Ended);
        chunk.Events.Where(agentEvent => agentEvent.Kind == AgentEventKind.Prompt).Should().ContainSingle();
    }

    [Fact]
    public void Parse_Should_EndTurn_When_UserInterruptsAToolUse()
    {
        string[] lines =
        [
            """{"type":"assistant","isSidechain":false,"sessionId":"s","message":{"role":"assistant","content":[{"type":"tool_use","id":"toolu_1","name":"Bash","input":{"command":"sleep 90"}}],"stop_reason":"tool_use"}}""",
            """{"type":"user","isSidechain":false,"sessionId":"s","message":{"role":"user","content":[{"type":"tool_result","content":"The user doesn't want to proceed with this tool use.","is_error":true,"tool_use_id":"toolu_1"}]}}""",
            """{"type":"user","isSidechain":false,"sessionId":"s","message":{"role":"user","content":[{"type":"text","text":"[Request interrupted by user for tool use]"}]}}"""
        ];

        _source.Parse(lines).TurnPhase.Should().Be(ObservedTurnPhase.Ended);
    }

    [Fact]
    public void Parse_Should_EndTurn_When_ApiErrorStopsTheTurn()
    {
        string[] lines =
        [
            """{"type":"user","isSidechain":false,"sessionId":"s","message":{"role":"user","content":"Fix it"}}""",
            """{"type":"assistant","isSidechain":false,"sessionId":"s","message":{"model":"<synthetic>","role":"assistant","content":[{"type":"text","text":"You've hit your 5-hour limit"}],"stop_reason":"stop_sequence"},"error":"rate_limit","isApiErrorMessage":true}"""
        ];

        var chunk = _source.Parse(lines);

        chunk.TurnPhase.Should().Be(ObservedTurnPhase.Ended);
        chunk.TurnCompleted.Should().BeFalse();
    }

    [Fact]
    public void Parse_Should_ReportNoTurnPhase_When_LogHasNoTurnEntries()
    {
        var chunk = _source.Parse(["""{"type":"custom-title","customTitle":"Login bug","sessionId":"s"}"""]);

        chunk.TurnPhase.Should().BeNull();
    }

    [Fact]
    public void Parse_Should_UseAgentName_When_NoCustomTitleExists()
    {
        var chunk = _source.Parse(["""{"type":"agent-name","agentName":"helper","sessionId":"s"}"""]);

        chunk.Title.Should().Be("helper");
        chunk.Events.Should().BeEmpty();
    }

    [Fact]
    public void FindLogFiles_Should_ReturnTopLevelRecentLogs_When_ProjectsContainSubagentFolders()
    {
        var project = Path.Combine(_root, "-repo-worktree");
        Directory.CreateDirectory(Path.Combine(project, Session, "subagents"));
        var recent = Path.Combine(project, $"{Session}.jsonl");
        var old = Path.Combine(project, "old.jsonl");
        File.WriteAllText(recent, "{}\n");
        File.WriteAllText(old, "{}\n");
        File.WriteAllText(Path.Combine(project, Session, "subagents", "agent-1.jsonl"), "{}\n");
        File.SetLastWriteTimeUtc(old, DateTime.UtcNow.AddDays(-30));

        var files = _source.FindLogFiles(DateTimeOffset.UtcNow.AddDays(-7));

        files.Should().Equal(recent);
    }

    [Fact]
    public void FindLogFiles_Should_ReturnEmpty_When_RootDoesNotExist()
    {
        _source.FindLogFiles(DateTimeOffset.MinValue).Should().BeEmpty();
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
