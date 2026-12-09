using System.Text.Json;
using Laneforge.Core.Agents.Observed;
using Laneforge.Core.Agents.Observed.Options;
using Laneforge.Core.Media.Models;
using Microsoft.Extensions.Options;

namespace Laneforge.Core.UnitTests.Tests.Observed;

public sealed class CodexObservedMediaTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "laneforge-tests", Guid.NewGuid().ToString("N"));
    private readonly CodexObservedSource _source;

    public CodexObservedMediaTests()
    {
        Directory.CreateDirectory(_root);
        _source = new CodexObservedSource(Options.Create(new ObservedSessionsOptions { CodexSessionsPath = _root }));
    }

    [Fact]
    public void Parse_Should_CaptureRolloutMedia_When_RolloutHasImagesAndSharedFiles()
    {
        var lines = File.ReadAllLines(Path.Combine(AppContext.BaseDirectory, "Fixtures", "Codex", "rollout-media-0.174.0.jsonl"));

        var events = _source.Parse(lines).Events;

        events.Select(agentEvent => (agentEvent.Kind, agentEvent.ToolUseId, agentEvent.MediaCaptures?.Single().Source)).Should().Equal(
            (AgentEventKind.ToolUse, "call_view", (MediaSources?)null),
            (AgentEventKind.ToolResult, "call_view", MediaSources.Tool),
            (AgentEventKind.ToolUse, "ig_01", null),
            (AgentEventKind.ToolResult, "ig_01", MediaSources.Generated),
            (AgentEventKind.ToolUse, "call_mcp", null),
            (AgentEventKind.ToolResult, "call_mcp", MediaSources.Tool),
            (AgentEventKind.ToolUse, "call_share", null),
            (AgentEventKind.ToolResult, "call_share", MediaSources.Sent));
        events[3].MediaCaptures![0].Should().BeEquivalentTo(
            new MediaCapture(MediaKind.Image, MediaSources.Generated, "ig_01.png", "image/png", TestImages.Png, Caption: "A red square"));
        events[3].ToolResultData.Should().Be("""{"status":"completed","revisedPrompt":"A red square","failure":null}""");
        events[7].MediaCaptures.Should().Equal(new MediaCapture(
            MediaKind.File,
            MediaSources.Sent,
            "report.pdf",
            MediaId: Guid.Parse("3f2b8a5e-7c1d-4e9a-b6f0-2d8c4a1e9b37")));
    }

    [Fact]
    public void Parse_Should_CaptureWrittenAndMentionedFiles_When_PatchWritesOutsideCwd()
    {
        var cwd = Path.Combine(_root, "lane");
        var output = Path.Combine(_root, "out", "notes.txt");
        var inside = Path.Combine(cwd, "README.md");
        Directory.CreateDirectory(Path.GetDirectoryName(output)!);
        File.WriteAllText(output, "notes");
        string[] lines =
        [
            $$$"""{"timestamp":"t","type":"session_meta","payload":{"id":"s","cwd":{{{Json(cwd)}}}}}""",
            $$$"""{"timestamp":"t","type":"event_msg","payload":{"type":"patch_apply_end","call_id":"call_p","success":true,"changes":{{{{Json(output)}}}:{"type":"add","content":"notes"},{{{Json(inside)}}}:{"type":"update","unified_diff":"+x"}},"status":"completed"}}""",
            $$$"""{"timestamp":"t","type":"response_item","payload":{"type":"message","role":"assistant","content":[{"type":"output_text","text":{{{Json($"Wrote `{output}`.")}}}}]}}"""
        ];

        var events = _source.Parse(lines).Events;

        events.Where(agentEvent => agentEvent.Kind == AgentEventKind.FileChange).Select(agentEvent => agentEvent.MediaCaptures?.Single())
            .Should().Equal(new MediaCapture(MediaKind.File, MediaSources.Written, "notes.txt", Path: output), null);
        events.Single(agentEvent => agentEvent.Kind == AgentEventKind.Text).MediaCaptures.Should().Equal(
            new MediaCapture(MediaKind.File, MediaSources.Mentioned, "notes.txt", Path: output));
    }

    public void Dispose()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
    }

    private static string Json(string value) => $"\"{JsonEncodedText.Encode(value)}\"";
}
