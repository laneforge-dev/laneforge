namespace Laneforge.Core.UnitTests.Tests.Git;

public sealed class GitDiffParserTests
{
    [Fact]
    public void Parse_Should_ReturnCountsAndOldSideHunks_When_PatchHasZeroContext()
    {
        const string patch = """
            diff --git a/src/App.cs b/src/App.cs
            index 1111111..2222222 100644
            --- a/src/App.cs
            +++ b/src/App.cs
            @@ -3,2 +3,3 @@ class App
            -old one
            -old two
            +new one
            +new two
            +new three
            @@ -10,0 +12 @@ class App
            +inserted
            diff --git a/docs/gone.md b/docs/gone.md
            deleted file mode 100644
            --- a/docs/gone.md
            +++ /dev/null
            @@ -1 +0,0 @@
            -bye
            """;

        var files = GitDiffParser.Parse(patch);

        files.Should().HaveCount(2);
        files[0].Path.Should().Be("src/App.cs");
        files[0].Additions.Should().Be(4);
        files[0].Deletions.Should().Be(2);
        files[0].Hunks.Should().Equal(new GitLineRange(3, 4), new GitLineRange(10, 10, IsInsertion: true));
        files[1].Path.Should().Be("docs/gone.md");
        files[1].Deletions.Should().Be(1);
        files[1].Hunks.Should().Equal(new GitLineRange(1, 1));
    }

    [Fact]
    public void Parse_Should_MarkBinaryAndKeepSpacesInPath_When_FileIsBinary()
    {
        const string patch = """
            diff --git a/assets/my logo.png b/assets/my logo.png
            index 1111111..2222222 100644
            Binary files a/assets/my logo.png and b/assets/my logo.png differ
            """;

        var file = GitDiffParser.Parse(patch).Should().ContainSingle().Subject;

        file.Path.Should().Be("assets/my logo.png");
        file.IsBinary.Should().BeTrue();
        file.Hunks.Should().BeEmpty();
    }

    [Fact]
    public void Parse_Should_UnquotePath_When_GitQuotesIt()
    {
        const string patch = """
            diff --git "a/docs/a\"b.md" "b/docs/a\"b.md"
            --- "a/docs/a\"b.md"
            +++ "b/docs/a\"b.md"
            @@ -1 +1 @@
            -x
            +y
            """;

        GitDiffParser.Parse(patch).Should().ContainSingle().Which.Path.Should().Be("docs/a\"b.md");
    }
}
