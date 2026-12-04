namespace Laneforge.Core.UnitTests.Tests.Git;

public sealed class GitOutputParserTests
{
    [Fact]
    public void ParseWorktrees_Should_ReadMainBranchDetachedAndPrunableEntries_When_OutputHasSeveralBlocks()
    {
        const string output =
            "worktree /repo\0HEAD aaa\0branch refs/heads/main\0\0" +
            "worktree /wt/agent one\0HEAD bbb\0branch refs/heads/claude/agent\0\0" +
            "worktree /wt/review\0HEAD ccc\0detached\0\0" +
            "worktree /wt/gone\0HEAD ddd\0branch refs/heads/old\0prunable gitdir file points to non-existent location\0\0";

        GitOutputParser.ParseWorktrees(output).Should().Equal(
            new GitWorktree("/repo", "aaa", "main", true, false, false),
            new GitWorktree("/wt/agent one", "bbb", "claude/agent", false, false, false),
            new GitWorktree("/wt/review", "ccc", null, false, false, false),
            new GitWorktree("/wt/gone", "ddd", "old", false, false, true));
    }

    [Fact]
    public void ParsePorcelainStatus_Should_MapStatusCodes_When_EntriesAreMixed()
    {
        const string output = " M src/a.cs\0M  src/b.cs\0A  src/c.cs\0 D src/d.cs\0?? docs/e f.md\0AM src/g.cs\0";

        GitOutputParser.ParsePorcelainStatus(output).Should().Equal(
            new GitFileChange("src/a.cs", FileChangeKind.Modified),
            new GitFileChange("src/b.cs", FileChangeKind.Modified),
            new GitFileChange("src/c.cs", FileChangeKind.Added),
            new GitFileChange("src/d.cs", FileChangeKind.Deleted),
            new GitFileChange("docs/e f.md", FileChangeKind.Added),
            new GitFileChange("src/g.cs", FileChangeKind.Added));
    }

    [Fact]
    public void ParseNameStatus_Should_ReadPairs_When_OutputIsNulSeparated()
    {
        GitOutputParser.ParseNameStatus("M\0src/a.cs\0A\0src/b.cs\0D\0src/c.cs\0").Should().Equal(
            new GitFileChange("src/a.cs", FileChangeKind.Modified),
            new GitFileChange("src/b.cs", FileChangeKind.Added),
            new GitFileChange("src/c.cs", FileChangeKind.Deleted));
    }

    [Fact]
    public void ParseBranches_Should_StripRefPrefix_When_RefsAreListed()
    {
        GitOutputParser.ParseBranches("refs/heads/main\0aaa\nrefs/heads/feature/x\0bbb\n").Should().Equal(
            new GitBranch("main", "aaa"),
            new GitBranch("feature/x", "bbb"));
    }

    [Fact]
    public void ParseLeftRightCount_Should_ReturnBehindThenAhead_When_CountsAreTabSeparated()
    {
        GitOutputParser.ParseLeftRightCount("3\t5\n").Should().Be((3, 5));
    }

    [Fact]
    public void Parsers_Should_ReturnEmptyLists_When_OutputIsEmpty()
    {
        GitOutputParser.ParseWorktrees(string.Empty).Should().BeEmpty();
        GitOutputParser.ParseBranches(string.Empty).Should().BeEmpty();
        GitOutputParser.ParseNameStatus(string.Empty).Should().BeEmpty();
        GitOutputParser.ParsePorcelainStatus(string.Empty).Should().BeEmpty();
    }
}
