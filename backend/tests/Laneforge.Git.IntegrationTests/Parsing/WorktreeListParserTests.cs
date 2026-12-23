using Laneforge.Git.Parsing;

namespace Laneforge.Git.IntegrationTests.Parsing;

public sealed class WorktreeListParserTests : ParserTestBase
{
    [Fact]
    public void Parses_real_output_with_locked_detached_and_prunable()
    {
        var detached = Repository.AddDetachedWorktree("detached one");
        var locked = Repository.AddWorktree("locked", "locked");
        Repository.Git(null, "worktree", "lock", "--reason", "busy", locked);
        var gone = Repository.AddWorktree("gone", "gone");
        Laneforge.Testing.Files.TestDirectory.Delete(gone);

        var worktrees = Parse<WorktreeListParser, IReadOnlyList<GitWorktree>>(RealGit("worktree", "list", "--porcelain", "-z"));

        worktrees.Should().HaveCount(4);
        worktrees[0].Should().Match<GitWorktree>(worktree => worktree.IsMain && worktree.Branch == "main");
        worktrees.Single(worktree => GitAssertions.SamePath(worktree.Path, detached)).Branch.Should().BeNull();
        worktrees.Single(worktree => worktree.Branch == "locked").Should().Match<GitWorktree>(worktree => worktree.IsLocked && worktree.LockReason == "busy");
        worktrees.Single(worktree => worktree.Branch == "gone").IsPrunable.Should().BeTrue();
    }

    [Fact]
    public void Empty_output() => Parse<WorktreeListParser, IReadOnlyList<GitWorktree>>("").Should().BeEmpty();
}
