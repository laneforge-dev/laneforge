using Laneforge.Agents.Common.Media;

namespace Laneforge.Agents.UnitTests.Media;

public sealed class MediaPathDetectorTests
{
    [Theory]
    [InlineData("See `src/a.cs:12`", "src/a.cs", 12)]
    [InlineData("See `C:\\work\\a.cs:12:4`", "C:\\work\\a.cs", 12)]
    [InlineData("[a](src/my%20file.md#L7-L9)", "src/my file.md", 7)]
    [InlineData("[a](<docs/my file.md>)", "docs/my file.md", null)]
    [InlineData("![shot](file:///C:/out/a.png)", "C:/out/a.png", null)]
    [InlineData("Wrote /tmp/out.png.", "/tmp/out.png", null)]
    [InlineData("Wrote C:\\out\\a.png, done", "C:\\out\\a.png", null)]
    [InlineData("Open ~/notes.md!", "~/notes.md", null)]
    public void Finds_paths_with_lines(string text, string path, int? line) =>
        MediaPathDetector.Detect(text).Should().Equal(new MediaPathMention(path, line));

    [Theory]
    [InlineData(null)]
    [InlineData("  ")]
    [InlineData("[site](https://example.com/a.png)")]
    [InlineData("Visit https://example.com/a.png")]
    [InlineData("[top](#intro)")]
    [InlineData("[mail](mailto:a@example.com)")]
    [InlineData("and/or 1/2")]
    [InlineData("```\n/tmp/a.png\n```")]
    [InlineData("`C:\\`")]
    public void Ignores_urls_anchors_and_code_blocks(string? text) => MediaPathDetector.Detect(text).Should().BeEmpty();

    [Fact]
    public void Keeps_the_order_of_the_text() =>
        MediaPathDetector.Detect("/tmp/1.png then `b/2.png` then [x](c/3.png) then /tmp/4.png").Select(mention => mention.Path)
            .Should().Equal("/tmp/1.png", "b/2.png", "c/3.png", "/tmp/4.png");
}
