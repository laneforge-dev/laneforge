using Laneforge.Git.Parsing;
using Laneforge.Git.Repositories;

namespace Laneforge.Git.IntegrationTests.Parsing;

public sealed class DiffParserTests : ParserTestBase
{
    [Fact]
    public void Parses_real_output_with_unicode_binary_added_and_deleted()
    {
        var baseCommit = Repository.Head();
        Repository.WriteFile("ä b.txt", "1\n2\n").WriteFile("README.md", "# Test\nx\n").DeleteFile("src/App.cs");
        File.WriteAllBytes(Path.Combine(Repository.Path, "data.bin"), [0, 1, 2]);
        Repository.CommitAll("Mixed");

        var files = Parse<DiffParser, IReadOnlyList<DiffFile>>(RealGit([.. GitArguments.Diff(GitDiffRange.Committed(baseCommit, "HEAD"))]));

        files.Single(file => file.Path == "ä b.txt").Should().Match<DiffFile>(file => file.Kind == GitChangeKind.Added && file.Additions == 2);
        files.Single(file => file.Path == "src/App.cs").Kind.Should().Be(GitChangeKind.Deleted);
        files.Single(file => file.Path == "data.bin").IsBinary.Should().BeTrue();
        files.Single(file => file.Path == "README.md").Hunks.Should().Equal(new GitLineRange(1, 1, true));
    }

    [Fact]
    public void Quoted_path_and_crlf()
    {
        var files = Parse<DiffParser, IReadOnlyList<DiffFile>>("diff --git \"a/tab\\there\" \"b/tab\\there\"\r\n@@ -3,2 +3,4 @@\r\n");

        files.Single().Should().Match<DiffFile>(file => file.Path == "tab\there" && file.Additions == 4 && file.Deletions == 2);
        files.Single().Hunks.Should().Equal(new GitLineRange(3, 4, false));
    }

    [Theory]
    [InlineData("")]
    [InlineData("@@ -1 +1 @@")]
    [InlineData("diff --git a/x b/x\n@@ -")]
    public void Empty_and_truncated(string output) =>
        Parse<DiffParser, IReadOnlyList<DiffFile>>(output).Should().HaveCountLessThanOrEqualTo(1);
}
