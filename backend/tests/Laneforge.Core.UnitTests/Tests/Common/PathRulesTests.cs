using Laneforge.Core.Common.FileSystem;

namespace Laneforge.Core.UnitTests.Tests.Common;

public sealed class PathRulesTests
{
    private readonly WindowsPathRules _windows = new();
    private readonly UnixPathRules _unix = new();

    [Theory]
    [InlineData("C:/Users/dev/repo", @"C:\Users\dev\repo")]
    [InlineData(@"C:\Users\dev\repo\", @"C:\Users\dev\repo")]
    [InlineData("C:/Users/dev/repo//", @"C:\Users\dev\repo")]
    [InlineData(@"C:\", @"C:\")]
    [InlineData("C:/", @"C:\")]
    public void Normalize_Should_UseBackslashesAndTrimTrailingSeparators_When_Windows(string path, string expected) =>
        _windows.Normalize(path).Should().Be(expected);

    [Theory]
    [InlineData("/Users/dev/repo/", "/Users/dev/repo")]
    [InlineData("/Users/dev/repo", "/Users/dev/repo")]
    [InlineData("/", "/")]
    [InlineData(@"/Users/dev/a\b", @"/Users/dev/a\b")]
    public void Normalize_Should_KeepBackslashesAndTrimTrailingSlash_When_Unix(string path, string expected) =>
        _unix.Normalize(path).Should().Be(expected);

    [Fact]
    public void AreSame_Should_IgnoreCaseAndSeparatorStyle_When_Windows() =>
        _windows.AreSame("C:/Users/Dev/Repo", @"c:\users\dev\repo\").Should().BeTrue();

    [Fact]
    public void AreSame_Should_RespectCase_When_Unix() =>
        _unix.AreSame("/Users/Dev/Repo", "/Users/dev/repo").Should().BeFalse();

    [Theory]
    [InlineData(@"C:\work\repo", "C:/Work/Repo", true)]
    [InlineData(@"C:\work\repo\src\app", "C:/work/repo", true)]
    [InlineData(@"C:\work\repository", @"C:\work\repo", false)]
    [InlineData(@"D:\work\repo", @"C:\work\repo", false)]
    [InlineData(@"C:\work", @"C:\", true)]
    public void IsSameOrUnder_Should_CompareWholeSegments_When_Windows(string path, string root, bool expected) =>
        _windows.IsSameOrUnder(path, root).Should().Be(expected);

    [Theory]
    [InlineData("/work/repo", "/work/repo/", true)]
    [InlineData("/work/repo/src", "/work/repo", true)]
    [InlineData("/work/repository", "/work/repo", false)]
    [InlineData("/Work/repo/src", "/work/repo", false)]
    public void IsSameOrUnder_Should_CompareWholeSegments_When_Unix(string path, string root, bool expected) =>
        _unix.IsSameOrUnder(path, root).Should().Be(expected);

    [Fact]
    public void RelativeChildPath_Should_ReturnGitStylePath_When_WindowsPathIsNested() =>
        _windows.RelativeChildPath("C:/Work/Repo/lanes/fix", @"c:\work\repo").Should().Be("lanes/fix");

    [Theory]
    [InlineData("/work/repo/lanes/fix", "/work/repo", "lanes/fix")]
    [InlineData("/work/repo", "/work/repo", null)]
    [InlineData("/work/repository/x", "/work/repo", null)]
    public void RelativeChildPath_Should_ReturnChildOnly_When_Unix(string path, string root, string? expected) =>
        _unix.RelativeChildPath(path, root).Should().Be(expected);
}
