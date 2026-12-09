using Laneforge.Core.Agents.Media;
using Laneforge.Core.Media.Models;

namespace Laneforge.Core.UnitTests.Tests.Agents.Media;

public sealed class AgentMediaScannerTests
{
    private static readonly string Root = OperatingSystem.IsWindows() ? @"C:\repo" : "/repo";
    private static readonly string Cwd = Path.Combine(Root, "lane");
    private static readonly string Outside = Path.Combine(Root, "out");

    [Fact]
    public void Written_Should_ReturnCapture_When_PathIsOutsideCwd()
    {
        var path = Path.Combine(Outside, "chart.png");

        var capture = Scanner().Written(path);

        capture.Should().Be(new MediaCapture(MediaKind.Image, MediaSources.Written, "chart.png", "image/png", Path: path));
    }

    [Fact]
    public void Written_Should_ReturnFileKind_When_ExtensionIsNotAnImage()
    {
        Scanner().Written(Path.Combine(Outside, "report.pdf"))!.Kind.Should().Be(MediaKind.File);
    }

    [Fact]
    public void Written_Should_ReturnNothing_When_PathIsInsideCwd()
    {
        var scanner = Scanner();

        scanner.Written(Path.Combine(Cwd, "src", "main.cs")).Should().BeNull();
        scanner.Written("src/main.cs").Should().BeNull();
        scanner.Written(Cwd).Should().BeNull();
    }

    [Fact]
    public void Written_Should_IgnoreCase_When_RunningOnWindows()
    {
        Assert.SkipUnless(OperatingSystem.IsWindows(), "Windows paths are case-insensitive only on Windows.");

        Scanner().Written(@"c:\REPO\LANE\src\main.cs").Should().BeNull();
    }

    [Fact]
    public void Written_Should_ReturnNothing_When_CwdIsUnknown()
    {
        new AgentMediaScanner(new FakeAgentMediaFiles()).Written(Path.Combine(Outside, "a.txt")).Should().BeNull();
    }

    [Fact]
    public void Mentioned_Should_ReturnExistingFiles_When_TextMentionsThem()
    {
        var relative = Path.Combine(Cwd, "docs", "guide.md");
        var absolute = Path.Combine(Outside, "shot.png");
        var scanner = Scanner(relative, absolute);

        var captures = scanner.Mentioned($"See `docs/guide.md:12` and {absolute}, not `missing.txt`.");

        captures.Should().Equal(
            new MediaCapture(MediaKind.File, MediaSources.Mentioned, "guide.md", null, Path: relative, Line: 12),
            new MediaCapture(MediaKind.Image, MediaSources.Mentioned, "shot.png", "image/png", Path: absolute));
    }

    [Fact]
    public void Mentioned_Should_ReturnEachFileOnce_When_TextRepeatsIt()
    {
        var file = Path.Combine(Cwd, "a.txt");

        Scanner(file).Mentioned("`a.txt` and again `a.txt`").Should().ContainSingle();
    }

    [Fact]
    public void Mentioned_Should_ReturnNothing_When_NoFileExists()
    {
        Scanner().Mentioned("See `docs/guide.md`").Should().BeNull();
    }

    [Fact]
    public void Mentioned_Should_SkipForeignAbsolutePaths_When_TheyDoNotBelongToThisPlatform()
    {
        var foreign = OperatingSystem.IsWindows() ? "/home/me/a.txt" : @"C:\Users\me\a.txt";

        Scanner().Resolve(foreign).Should().BeNull();
    }

    [Fact]
    public void ImageFile_Should_ReadBytes_When_FileExists()
    {
        var path = Path.Combine(Outside, "gen.png");

        var capture = Scanner(path).ImageFile(path, MediaSources.Generated, "A cat");

        capture.Should().BeEquivalentTo(new MediaCapture(MediaKind.Image, MediaSources.Generated, "gen.png", "image/png", TestImages.Png, Caption: "A cat"));
    }

    private static AgentMediaScanner Scanner(params string[] files) =>
        new(new FakeAgentMediaFiles(files), TestPlatform.PathRules) { Cwd = Cwd };
}
