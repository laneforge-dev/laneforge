using System.Text.Json;
using Laneforge.Core.Agents.Observed;
using Laneforge.Core.Agents.Observed.Options;
using Laneforge.Core.Media.Models;
using Microsoft.Extensions.Options;

namespace Laneforge.Core.UnitTests.Tests.Observed;

public sealed class ClaudeCodeObservedMediaTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "laneforge-tests", Guid.NewGuid().ToString("N"));
    private readonly ClaudeCodeObservedSource _source;

    public ClaudeCodeObservedMediaTests()
    {
        Directory.CreateDirectory(_root);
        _source = new ClaudeCodeObservedSource(Options.Create(new ObservedSessionsOptions { ClaudeProjectsPath = _root }));
    }

    [Fact]
    public void Parse_Should_CaptureReadImage_When_TranscriptHasAnImageToolResult()
    {
        var lines = File.ReadAllLines(Path.Combine(AppContext.BaseDirectory, "Fixtures", "ClaudeCode", "transcript-read-image-2.1.335.jsonl"));

        var chunk = _source.Parse(lines);

        chunk.Events.Single(agentEvent => agentEvent.Kind == AgentEventKind.ToolResult).MediaCaptures.Should().ContainSingle()
            .Which.Should().BeEquivalentTo(new MediaCapture(MediaKind.Image, MediaSources.Tool, "screenshot.png", "image/png", TestImages.Png));
    }

    [Fact]
    public void Parse_Should_CaptureWrittenAndMentionedFiles_When_TranscriptWritesOutsideCwd()
    {
        var cwd = Path.Combine(_root, "lane");
        var output = Path.Combine(_root, "out", "summary.md");
        Directory.CreateDirectory(Path.GetDirectoryName(output)!);
        File.WriteAllText(output, "done");
        string[] lines =
        [
            $$$"""{"type":"assistant","cwd":{{{Json(cwd)}}},"sessionId":"s","message":{"role":"assistant","content":[{"type":"tool_use","id":"toolu_w","name":"Write","input":{"file_path":{{{Json(output)}}},"content":"done"}}]}}""",
            $$$"""{"type":"assistant","cwd":{{{Json(cwd)}}},"sessionId":"s","message":{"role":"assistant","content":[{"type":"text","text":{{{Json($"Saved [the summary]({output.Replace('\\', '/')}).")}}}}]}}"""
        ];

        var chunk = _source.Parse(lines);

        chunk.Events.Single(agentEvent => agentEvent.Kind == AgentEventKind.FileChange).MediaCaptures.Should().Equal(
            new MediaCapture(MediaKind.File, MediaSources.Written, "summary.md", Path: output));
        chunk.Events.Single(agentEvent => agentEvent.Kind == AgentEventKind.Text).MediaCaptures.Should().Equal(
            new MediaCapture(MediaKind.File, MediaSources.Mentioned, "summary.md", Path: output));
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
