using Laneforge.Core.Agents.Media;

namespace Laneforge.Core.UnitTests.Tests.Agents.Media;

public sealed class MediaPathDetectorTests
{
    [Theory]
    [InlineData("Saved to `/tmp/out/report.pdf`.", "/tmp/out/report.pdf", null)]
    [InlineData("See `src/app.ts:42:7` for details", "src/app.ts", 42)]
    [InlineData("Open `C:\\Users\\me\\out.png`", "C:\\Users\\me\\out.png", null)]
    [InlineData("Wrote /home/me/out/chart.png, done", "/home/me/out/chart.png", null)]
    [InlineData("Wrote C:\\Temp\\chart.png.", "C:\\Temp\\chart.png", null)]
    [InlineData("Wrote C:/Temp/chart.png and more", "C:/Temp/chart.png", null)]
    [InlineData("Share at \\\\server\\share\\deck.pptx now", "\\\\server\\share\\deck.pptx", null)]
    [InlineData("Error in /repo/lane/src/main.rs:12:3", "/repo/lane/src/main.rs", 12)]
    [InlineData("Home file ~/notes/todo.md", "~/notes/todo.md", null)]
    [InlineData("Check [the report](/tmp/report.html)", "/tmp/report.html", null)]
    [InlineData("Check [the report](<C:/My Files/report.html>)", "C:/My Files/report.html", null)]
    [InlineData("Check [main](src/main.cs#L12)", "src/main.cs", 12)]
    [InlineData("Check [main](file:///C:/repo/main.cs)", "C:/repo/main.cs", null)]
    [InlineData("Check [main](file:///home/me/main.cs)", "/home/me/main.cs", null)]
    [InlineData("Check [file](docs/My%20Notes.md)", "docs/My Notes.md", null)]
    [InlineData("See `Makefile:3`", "Makefile", 3)]
    public void Detect_Should_FindPath_When_TextMentionsIt(string text, string path, int? line)
    {
        MediaPathDetector.Detect(text).Should().Equal(new MediaPathMention(path, line));
    }

    [Theory]
    [InlineData("Visit https://example.com/a/b.png today")]
    [InlineData("Visit [docs](https://example.com/docs)")]
    [InlineData("Mail [me](mailto:me@example.com)")]
    [InlineData("Jump [up](#heading)")]
    [InlineData("Use `foo:bar` or `http://x/y`")]
    [InlineData("and/or 1/2 a/b")]
    [InlineData("")]
    [InlineData("```\n/tmp/in/fence.txt\n```")]
    public void Detect_Should_IgnoreText_When_ItHasNoPath(string text)
    {
        MediaPathDetector.Detect(text).Should().BeEmpty();
    }

    [Fact]
    public void Detect_Should_ReturnMentionsInOrder_When_TextHasSeveralKinds()
    {
        var mentions = MediaPathDetector.Detect("First /a/one.txt, then `two.txt`, then [three](/c/three.txt).");

        mentions.Select(mention => mention.Path).Should().Equal("/a/one.txt", "two.txt", "/c/three.txt");
    }
}
