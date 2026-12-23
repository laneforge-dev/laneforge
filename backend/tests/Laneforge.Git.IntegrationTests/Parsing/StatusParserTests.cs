using Laneforge.Git.Parsing;
using Laneforge.Git.Repositories;

namespace Laneforge.Git.IntegrationTests.Parsing;

public sealed class StatusParserTests : ParserTestBase
{
    [Fact]
    public void Parses_headers_files_conflicts_and_nested_repositories()
    {
        Repository.WithMergeInProgress("conflict.txt");
        Repository.WriteFile("README.md", "dirty\n").WriteFile("new dir/ä.txt", "x\n");
        Repository.AddNestedWorktree("nested", "nested");

        var status = Parse<StatusParser, StatusParseResult>(RealGit([.. GitArguments.Status(true, true)]));

        status.Branch.Should().Be("main");
        status.Head.Should().Be(Repository.Head());
        status.Conflicted.Should().Equal("conflict.txt");
        status.Files.Should().Contain(new GitFileChange("README.md", GitChangeKind.Modified));
        status.Untracked.Should().Contain("new dir/ä.txt");
        status.UntrackedDirectories.Should().Equal("nested/");
    }

    [Fact]
    public void Unborn_branch()
    {
        var status = Parse<StatusParser, StatusParseResult>("# branch.oid (initial)\0# branch.head main\0");

        status.Head.Should().BeNull();
        status.Branch.Should().Be("main");
    }

    [Fact]
    public void Detached_with_upstream_counts()
    {
        var status = Parse<StatusParser, StatusParseResult>("# branch.oid abc\0# branch.head (detached)\0# branch.upstream origin/main\0# branch.ab +2 -3\0");

        status.Branch.Should().BeNull();
        status.Upstream.Should().Be(new GitUpstream("origin/main", new GitDivergence(3, 2)));
    }
}
