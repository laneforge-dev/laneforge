namespace Laneforge.Git.IntegrationTests.Repositories;

public sealed class LocateTests : GitTestBase
{
    [Fact]
    public async Task Locates_main_worktree_and_conventional_base()
    {
        var location = await Git.LocateAsync(Repository.Path, null, Token);

        GitAssertions.SamePath(location.MainWorktreePath, Repository.Path).Should().BeTrue();
        location.BaseBranch.Should().Be("main");
    }

    [Fact]
    public async Task Linked_worktree_resolves_to_main_worktree()
    {
        var worktree = Repository.AddWorktree("lane", "feature");

        var location = await Git.LocateAsync(worktree, null, Token);

        GitAssertions.SamePath(location.MainWorktreePath, Repository.Path).Should().BeTrue();
    }

    [Fact]
    public async Task Origin_head_wins_over_conventional_names()
    {
        Repository.CreateBranch("develop");
        Repository.AddOrigin();
        Repository.Git(null, "push", "--quiet", "origin", "develop");
        Repository.Git(null, "symbolic-ref", "refs/remotes/origin/HEAD", "refs/remotes/origin/develop");

        var location = await Git.LocateAsync(Repository.Path, null, Token);

        location.BaseBranch.Should().Be("develop");
    }

    [Fact]
    public async Task Requested_base_is_used_when_present()
    {
        Repository.CreateBranch("release");

        var location = await Git.LocateAsync(Repository.Path, "release", Token);

        location.BaseBranch.Should().Be("release");
    }

    [Fact]
    public async Task Missing_requested_base_is_reported()
    {
        var act = () => Git.LocateAsync(Repository.Path, "nope", Token);

        await act.Should().ThrowAsync<BaseBranchNotFoundException>();
    }

    [Fact]
    public async Task Folder_outside_a_repository_is_reported()
    {
        var folder = Path.Combine(Repository.RootPath, "plain");
        Directory.CreateDirectory(folder);

        var act = () => Git.LocateAsync(folder, null, Token);

        await act.Should().ThrowAsync<NotAGitRepositoryException>();
    }

    [Fact]
    public async Task Bare_repository_is_reported()
    {
        var bare = Repository.AddOrigin();

        var act = () => Git.LocateAsync(bare, null, Token);

        await act.Should().ThrowAsync<BareRepositoryException>();
    }

    [Fact]
    public async Task Locate_runs_at_most_three_processes()
    {
        Harness.Processes.Reset();

        await Git.LocateAsync(Repository.Path, null, Token);

        Harness.Processes.Count.Should().BeLessThanOrEqualTo(3);
    }
}
