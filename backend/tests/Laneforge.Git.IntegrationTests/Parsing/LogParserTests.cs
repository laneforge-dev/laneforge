using Laneforge.Git.Parsing;
using Laneforge.Git.Repositories;

namespace Laneforge.Git.IntegrationTests.Parsing;

public sealed class LogParserTests : ParserTestBase
{
    [Fact]
    public void Parses_real_output_with_and_without_files()
    {
        var baseCommit = Repository.Head();
        Repository.WriteFile("a.txt", "a\n").CommitAll("First");
        Repository.Git(null, "commit", "--allow-empty", "--quiet", "--message", "Empty");

        var withFiles = Parse<LogParser, IReadOnlyList<GitCommit>>(RealGit([.. GitArguments.Log(new GitLogRange(baseCommit, "HEAD", 10))]));
        var withoutFiles = Parse<LogParser, IReadOnlyList<GitCommit>>(RealGit([.. GitArguments.Log(new GitLogRange(baseCommit, "HEAD", 10) { IncludeFiles = false })]));

        withFiles.Select(commit => commit.Subject).Should().Equal("Empty", "First");
        withFiles[1].Files.Should().Equal(new GitFileChange("a.txt", GitChangeKind.Added));
        withFiles[0].Files.Should().BeEmpty();
        withoutFiles.Should().HaveCount(2);
    }

    [Fact]
    public void Truncated_header_is_skipped() =>
        Parse<LogParser, IReadOnlyList<GitCommit>>("\u001eabc\u001fsubject").Should().BeEmpty();
}
