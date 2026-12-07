using Laneforge.Core.Agents.Observed;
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
