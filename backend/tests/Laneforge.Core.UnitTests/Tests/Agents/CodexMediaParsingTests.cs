using System.Text.Json;
using Laneforge.Core.Agents.Media;
using Laneforge.Core.Media.Models;

namespace Laneforge.Core.UnitTests.Tests.Agents;

public sealed class CodexMediaParsingTests
{
    private static readonly string Root = OperatingSystem.IsWindows() ? @"C:\repo" : "/repo";
    private static readonly string Cwd = Path.Combine(Root, "lane");
    private static readonly string Outside = Path.Combine(Root, "out");
    private static readonly Guid MediaId = Guid.Parse("3f2b8a5e-7c1d-4e9a-b6f0-2d8c4a1e9b37");

    [Fact]
    public void Parse_Should_CaptureViewedImage_When_ImageViewCompletes()
    {
        var image = Path.Combine(Outside, "shot.png");

        var events = Completed(Parser(image), $$"""{"type":"imageView","id":"iv1","path":{{Json(image)}}}""");

        events.Should().HaveCount(2);
        events[0].Should().Be(new AgentEvent(AgentEventKind.ToolUse, ToolName: "imageView", ToolUseId: "iv1", ToolInput: $$"""{"path":{{Json(image)}}}"""));
        events[1].Kind.Should().Be(AgentEventKind.ToolResult);
        events[1].MediaCaptures.Should().ContainSingle().Which.Should().BeEquivalentTo(
            new MediaCapture(MediaKind.Image, MediaSources.Tool, "shot.png", "image/png", TestImages.Png));
    }

    [Fact]
    public void Parse_Should_ReportProgressThenImage_When_ImageGenerationStartsAndCompletes()
    {
        var saved = Path.Combine(Outside, "ig_1.png");
        var parser = Parser(saved);

        var started = Parse(parser, "item/started", """{"item":{"type":"imageGeneration","id":"ig_1","status":"inProgress","revisedPrompt":null,"result":""},"threadId":"t","turnId":"x"}""");
        var completed = Completed(parser, $$"""{"type":"imageGeneration","id":"ig_1","status":"completed","revisedPrompt":"A red square","result":"","savedPath":{{Json(saved)}}}""");

        started.Should().Equal(new AgentEvent(
            AgentEventKind.ToolUse,
            ToolName: "imageGeneration",
            ToolUseId: "ig_1",
            ToolResultData: """{"status":"inProgress","revisedPrompt":null,"failure":null}"""));
        completed.Should().ContainSingle();
        completed[0].Should().Be(new AgentEvent(
            AgentEventKind.ToolResult,
            Text: "A red square",
            ToolUseId: "ig_1",
            ToolResultData: """{"status":"completed","revisedPrompt":"A red square","failure":null}""",
            MediaCaptures: completed[0].MediaCaptures));
        completed[0].MediaCaptures.Should().ContainSingle().Which.Should().BeEquivalentTo(
            new MediaCapture(MediaKind.Image, MediaSources.Generated, "ig_1.png", "image/png", TestImages.Png, Caption: "A red square"));
    }

    [Fact]
    public void Parse_Should_ReportUsageLimit_When_ImageGenerationFails()
    {
        var events = Completed(
            Parser(),
            """{"type":"imageGeneration","id":"ig_2","status":"failed","revisedPrompt":null,"result":"","savedPath":null,"failure":{"type":"usageLimitExceeded","limitId":"images","resetsAt":1796673662}}""");

        events.Select(agentEvent => agentEvent.Kind).Should().Equal(AgentEventKind.ToolUse, AgentEventKind.ToolResult);
        events[1].IsError.Should().BeTrue();
        events[1].MediaCaptures.Should().BeNull();
        events[1].ToolResultData.Should().Be("""{"status":"failed","revisedPrompt":null,"failure":{"type":"usageLimitExceeded","resetsAt":1796673662}}""");
    }

    [Fact]
    public void Parse_Should_ReportCompletedWithoutImage_When_NothingWasSaved()
    {
        var events = Completed(Parser(), """{"type":"imageGeneration","id":"ig_3","status":"completed","revisedPrompt":null,"result":"","savedPath":null}""");

        events[1].ToolResultData.Should().Be("""{"status":"completed","revisedPrompt":null,"failure":null}""");
        events[1].MediaCaptures.Should().BeNull();
    }

    [Fact]
    public void Parse_Should_CaptureMcpImages_When_McpToolReturnsImageContent()
    {
        var events = Completed(
            Parser(),
            $$"""{"type":"mcpToolCall","id":"mcp1","server":"playwright","tool":"browser_take_screenshot","status":"completed","arguments":{},"result":{"content":[{"type":"text","text":"ok"},{"type":"image","data":"{{TestImages.PngBase64}}","mimeType":"image/png"}]},"error":null,"durationMs":5}""");

        events[1].MediaCaptures.Should().ContainSingle().Which.Should().BeEquivalentTo(
            new MediaCapture(MediaKind.Image, MediaSources.Tool, "image.png", "image/png", TestImages.Png));
    }

    [Fact]
    public void Parse_Should_CaptureDynamicToolImages_When_ContentItemsHoldDataUrls()
    {
        var events = Completed(
            Parser(),
            $$"""{"type":"dynamicToolCall","id":"d1","tool":"render","status":"completed","arguments":{},"contentItems":[{"type":"inputImage","imageUrl":"data:image/png;base64,{{TestImages.PngBase64}}"},{"type":"inputImage","imageUrl":"https://example.com/x.png"}],"durationMs":1}""");

        events[1].MediaCaptures.Should().ContainSingle().Which.MediaType.Should().Be("image/png");
    }

    [Fact]
    public void Parse_Should_LinkSharedMedia_When_ShareFileReturnsStructuredContent()
    {
        var events = Completed(
            Parser(),
            """{"type":"mcpToolCall","id":"mcp2","server":"laneforge","tool":"share_file","status":"completed","arguments":{"path":"out/chart.png"},"result":{"content":[{"type":"text","text":"shared"}],"structuredContent":{"mediaId":"3f2b8a5e-7c1d-4e9a-b6f0-2d8c4a1e9b37"}},"error":null}""");

        events[0].ToolName.Should().Be("mcp__laneforge__share_file");
        events[1].MediaCaptures.Should().Equal(new MediaCapture(MediaKind.Image, MediaSources.Sent, "chart.png", "image/png", MediaId: MediaId));
    }

    [Fact]
    public void Parse_Should_CaptureWrittenFiles_When_FileChangeTouchesFilesOutsideCwd()
    {
        var added = Path.Combine(Outside, "notes.txt");
        var inside = Path.Combine(Cwd, "README.md");
        var moved = Path.Combine(Outside, "moved.cs");
        var deleted = Path.Combine(Outside, "gone.txt");

        var events = Completed(
            Parser(),
            $$"""{"type":"fileChange","id":"p1","status":"completed","changes":[{"path":{{Json(added)}},"kind":{"type":"add"},"diff":"+"},{"path":{{Json(inside)}},"kind":{"type":"update","move_path":null},"diff":"+"},{"path":{{Json(inside)}},"kind":{"type":"update","move_path":{{Json(moved)}}},"diff":"+"},{"path":{{Json(deleted)}},"kind":{"type":"delete"},"diff":"-"}]}""");

        events.Where(agentEvent => agentEvent.Kind == AgentEventKind.FileChange)
            .Select(agentEvent => agentEvent.MediaCaptures?.Single().Path)
            .Should().Equal(added, null, moved, null);
    }

    [Fact]
    public void Parse_Should_CaptureMentionedFiles_When_AgentMessageNamesThem()
    {
        var file = Path.Combine(Outside, "summary.pdf");

        var events = Completed(Parser(file), $$"""{"type":"agentMessage","id":"m1","text":{{Json($"Wrote {file}.")}}}""");

        events.Should().ContainSingle().Which.MediaCaptures.Should().Equal(
            new MediaCapture(MediaKind.File, MediaSources.Mentioned, "summary.pdf", Path: file));
    }

    private static CodexEventParser Parser(params string[] files) =>
        new(new AgentMediaScanner(new FakeAgentMediaFiles(files), TestPlatform.PathRules) { Cwd = Cwd });

    private static IReadOnlyList<AgentEvent> Completed(CodexEventParser parser, string item) =>
        Parse(parser, "item/completed", $$"""{"item":{{item}},"threadId":"t","turnId":"x","completedAtMs":1}""");

    private static IReadOnlyList<AgentEvent> Parse(CodexEventParser parser, string method, string parameters)
    {
        using var document = JsonDocument.Parse(parameters);
        return parser.Parse(method, document.RootElement.Clone());
    }

    private static string Json(string value) => $"\"{JsonEncodedText.Encode(value)}\"";
}
