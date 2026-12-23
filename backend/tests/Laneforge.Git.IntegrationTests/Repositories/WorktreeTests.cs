namespace Laneforge.Git.IntegrationTests.Repositories;

public sealed class WorktreeTests : GitTestBase
{
    [Fact]
    public async Task Direct_add_remove_and_prune()
    {
        var path = Path.Combine(Repository.RootPath, "worktrees", "direct");

        var added = await Repo.Worktree.AddAsync(new GitWorktreeAdd(path, "direct", "main"), Token);

        added.Branch.Should().Be("direct");
        GitAssertions.HaveWorktreeAt(Repository, path, "direct");
        await Repo.Worktree.RemoveAsync(path, force: false, Token);
        await Repo.Worktree.RemoveAsync(path, force: false, Token);
        await Repo.Worktree.PruneAsync(Token);
        (await Repo.Worktree.ListAsync(Token)).Should().ContainSingle();
    }

    [Fact]
    public async Task Existing_branch_is_rejected()
    {
        var act = () => Repo.Worktree.AddAsync(new GitWorktreeAdd(Path.Combine(Repository.RootPath, "x"), "main", "main"), Token);

        await act.Should().ThrowAsync<GitBranchExistsException>();
    }

    [Fact]
    public async Task Dirty_remove_without_force_is_reported()
    {
        var lane = Repository.AddWorktree("dirty", "dirty");
        Repository.WriteFile("dirty.txt", "x\n", lane);

        var act = () => Repo.Worktree.RemoveAsync(lane, force: false, Token);

        await act.Should().ThrowAsync<GitWorktreeDirtyException>();
        await Repo.Worktree.RemoveAsync(lane, force: true, Token);
        Directory.Exists(lane).Should().BeFalse();
    }
}
