using System.Text.Json;
using Laneforge.Core.Agents.Media;
using Laneforge.Core.Media.Models;

namespace Laneforge.Core.UnitTests.Tests.Agents;

public sealed class ClaudeCodeMediaParsingTests
{
    private static readonly string Root = OperatingSystem.IsWindows() ? @"C:\repo" : "/repo";
    private static readonly string Cwd = Path.Combine(Root, "lane");
    private static readonly string Outside = Path.Combine(Root, "out");

    [Fact]
    public void Parse_Should_CaptureToolImages_When_McpResultHasImageParts()
    {
        var parser = new ClaudeCodeEventParser(new ClaudeCodeMedia());
        var path = Path.Combine(AppContext.BaseDirectory, "Fixtures", "ClaudeCode", "stream-mcp-image.jsonl");

        var result = File.ReadLines(path).SelectMany(parser.Parse).Single(agentEvent => agentEvent.Kind == AgentEventKind.ToolResult);

        result.Text.Should().Be("Took the screenshot");
        result.MediaCaptures.Should().ContainSingle().Which.Should().BeEquivalentTo(
            new MediaCapture(MediaKind.Image, MediaSources.Tool, "image.png", "image/png", TestImages.Png));
    }

    [Fact]
    public void Parse_Should_NameImageAfterReadPath_When_ReadReturnsOnlyTheSidecar()
    {
        var parser = Parser();
        parser.Parse(ToolUse("toolu_r", "Read", """{"file_path":"/tmp/shot.jpg"}"""));

        var result = parser.Parse(
            $$$$"""{"type":"user","message":{"role":"user","content":[{"type":"tool_result","tool_use_id":"toolu_r","content":[]}]},"tool_use_result":{"type":"image","file":{"base64":"{{{{TestImages.PngBase64}}}}","type":"image/png","originalSize":70}}}""");

        result.Should().ContainSingle().Which.MediaCaptures.Should().ContainSingle().Which.Should().BeEquivalentTo(
            new MediaCapture(MediaKind.Image, MediaSources.Tool, "shot.jpg", "image/png", TestImages.Png));
    }

    [Fact]
    public void Parse_Should_CaptureWrittenFile_When_WriteTargetsAFileOutsideCwd()
    {
        var target = Path.Combine(Outside, "report.md");
        var parser = Parser();

        var events = parser.Parse(ToolUse("toolu_w", "Write", $$"""{"file_path":{{Json(target)}},"content":"x"}"""));

        events.Should().HaveCount(2);
        events[0].MediaCaptures.Should().BeNull();
        events[1].Should().Be(new AgentEvent(
            AgentEventKind.FileChange,
            ToolName: "Write",
            ToolUseId: "toolu_w",
            FilePath: target,
            MediaCaptures: events[1].MediaCaptures));
        events[1].MediaCaptures.Should().Equal(new MediaCapture(MediaKind.File, MediaSources.Written, "report.md", Path: target));
    }

    [Theory]
    [InlineData("Edit", "file_path")]
    [InlineData("MultiEdit", "file_path")]
    [InlineData("NotebookEdit", "notebook_path")]
    public void Parse_Should_SkipWrittenCapture_When_EditTargetsTheWorktree(string tool, string key)
    {
        var target = Path.Combine(Cwd, "src", "a.txt");

        var events = Parser().Parse(ToolUse("toolu_e", tool, $$"""{"{{key}}":{{Json(target)}}}"""));

        events.Should().Contain(agentEvent => agentEvent.Kind == AgentEventKind.FileChange)
            .Which.MediaCaptures.Should().BeNull();
    }

    [Fact]
    public void Parse_Should_CaptureMentionedFiles_When_AssistantTextNamesExistingFiles()
    {
        var file = Path.Combine(Cwd, "docs", "guide.md");
        var parser = Parser(file);

        var events = parser.Parse("""{"type":"assistant","message":{"role":"assistant","content":[{"type":"text","text":"Updated `docs/guide.md:4` and `missing.md`."}]}}""");

        events.Should().ContainSingle().Which.MediaCaptures.Should().Equal(
            new MediaCapture(MediaKind.File, MediaSources.Mentioned, "guide.md", Path: file, Line: 4));
    }

    [Fact]
    public void Parse_Should_LinkSharedMedia_When_ShareFileReturnsAMediaId()
    {
        var parser = Parser();
        parser.Parse(ToolUse("toolu_s", "mcp__plugin_laneforge_laneforge__share_file", """{"path":"out/deck.pptx"}"""));

        var events = parser.Parse(
            """{"type":"user","message":{"role":"user","content":[{"type":"tool_result","tool_use_id":"toolu_s","content":[{"type":"text","text":"{\"mediaId\":\"3f2b8a5e-7c1d-4e9a-b6f0-2d8c4a1e9b37\"}"}]}]},"tool_use_result":[{"type":"text","text":"{\"mediaId\":\"3f2b8a5e-7c1d-4e9a-b6f0-2d8c4a1e9b37\"}"}]}""");

        events.Should().ContainSingle().Which.MediaCaptures.Should().Equal(new MediaCapture(
            MediaKind.File,
            MediaSources.Sent,
            "deck.pptx",
            MediaId: Guid.Parse("3f2b8a5e-7c1d-4e9a-b6f0-2d8c4a1e9b37")));
    }

    [Fact]
    public void Parse_Should_SkipSharedMedia_When_ShareFileFailed()
    {
        var parser = Parser();
        parser.Parse(ToolUse("toolu_s", "mcp__plugin_laneforge_laneforge__share_file", """{"path":"nope.txt"}"""));

        var events = parser.Parse(
            """{"type":"user","message":{"role":"user","content":[{"type":"tool_result","tool_use_id":"toolu_s","is_error":true,"content":"File not found"}]}}""");

        events.Should().ContainSingle().Which.MediaCaptures.Should().BeNull();
    }

    private static ClaudeCodeEventParser Parser(params string[] files)
    {
        var parser = new ClaudeCodeEventParser(new ClaudeCodeMedia(new AgentMediaScanner(new FakeAgentMediaFiles(files), TestPlatform.PathRules)));
        parser.Parse($$"""{"type":"system","subtype":"init","cwd":{{Json(Cwd)}},"session_id":"s","model":"m"}""");
        return parser;
    }

    private static string ToolUse(string id, string name, string input) =>
        $$$"""{"type":"assistant","message":{"role":"assistant","content":[{"type":"tool_use","id":"{{{id}}}","name":"{{{name}}}","input":{{{input}}}}]}}""";

    private static string Json(string value) => $"\"{JsonEncodedText.Encode(value)}\"";
}
