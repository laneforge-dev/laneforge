using Laneforge.Core.Agents.Observed;
using Laneforge.Core.Agents.Observed.Options;
using Microsoft.Extensions.Options;

namespace Laneforge.Core.UnitTests.Tests.Observed;

public sealed class LiveMessageTranscriptTests
{
    private readonly ClaudeCodeObservedSource _source =
        new(Options.Create(new ObservedSessionsOptions { ClaudeProjectsPath = Path.GetTempPath() }));

    private readonly CodexObservedSource _codexSource =
        new(Options.Create(new ObservedSessionsOptions { CodexSessionsPath = Path.GetTempPath() }));

    [Fact]
    public void Parse_Should_ReadLaneforgeMessagesAsPrompts_When_DeliveredByStopHookOrWake()
    {
        string[] lines =
        [
            """{"type":"user","sessionId":"s","isMeta":true,"message":{"role":"user","content":"Stop hook feedback:\nThe user sent this message through Laneforge. Treat it as the user's next prompt:\n\nRun the tests"}}""",
            """{"type":"user","sessionId":"s","message":{"role":"user","content":"<task-notification>\n<summary>Stop hook feedback</summary>\n</task-notification>\n<system-reminder>\nStop hook blocking error from command \"Stop\": The user sent this message through Laneforge. Treat these as the user's next prompts, in order:\n\nFirst\n\n---\n\nSecond\n\n</system-reminder>"}}""",
            """{"type":"user","sessionId":"s","isMeta":true,"message":{"role":"user","content":"Some other meta text"}}""",
            """{"type":"user","sessionId":"s","message":{"role":"user","content":"Please mention Laneforge in the README"}}"""
        ];

        var chunk = _source.Parse(lines);

        chunk.Events.Select(agentEvent => (agentEvent.Kind, agentEvent.Text)).Should().Equal(
            (AgentEventKind.Prompt, "Run the tests"),
            (AgentEventKind.Prompt, "First"),
            (AgentEventKind.Prompt, "Second"),
            (AgentEventKind.Prompt, "Please mention Laneforge in the README"));
    }

    [Fact]
    public void Extract_Should_ReturnOriginalMessages_When_TextWasFormatted()
    {
        LiveMessageMarker.Extract(LiveMessageMarker.Format(["one line"])).Should().Equal("one line");
        LiveMessageMarker.Extract(LiveMessageMarker.Format(["a\nb", "c"])).Should().Equal("a\nb", "c");
    }

    [Fact]
    public void Parse_Should_ReadLaneforgeMessageAsPrompt_When_DeliveredByCodexStopHook()
    {
        var reason = LiveMessageMarker.Format(["Run the tests"]);
        string[] lines =
        [
            """{"timestamp":"t","type":"session_meta","payload":{"id":"s","cwd":"/tmp"}}""",
            $$$$"""{"timestamp":"t","type":"response_item","payload":{"type":"message","role":"user","content":[{"type":"input_text","text":"<hook_prompt hook_run_id=\"stop:2:/tmp/hooks.json\">{{{{reason.Replace("\n", "\\n")}}}}</hook_prompt>"}]}}"""
        ];

        var chunk = _codexSource.Parse(lines);

        chunk.Events.Select(agentEvent => (agentEvent.Kind, agentEvent.Text)).Should().Equal(
            (AgentEventKind.Prompt, "Run the tests"));
    }

    [Theory]
    [InlineData("The user sent this message through Laneforge.")]
    [InlineData("Talk about Laneforge")]
    [InlineData(null)]
    public void Extract_Should_ReturnNothing_When_TextIsNoLaneforgeMessage(string? text) =>
        LiveMessageMarker.Extract(text).Should().BeEmpty();
}
