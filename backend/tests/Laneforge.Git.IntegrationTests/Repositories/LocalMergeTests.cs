namespace Laneforge.Git.IntegrationTests.Repositories;

public sealed class LocalMergeTests : GitTestBase
{
    [Fact]
    public async Task No_fast_forward_merge_of_up_to_date_lane()
    {
        var lane = Repository.AddWorktree("lane", "feature");
        Repository.WriteFile("feature.txt", "f\n", lane).CommitAll("Feature", lane);

        (await Repo.CheckLocalMergeAsync("main", "feature", Token)).Should().Be(new GitLocalMergeCheck(GitLocalMergeBlocker.None, 1));
        var result = await Repo.MergeAsync(new GitMergeRequest("feature", GitMergeMode.NoFastForward), Token);

        result.Outcome.Should().Be(GitMergeOutcome.Merged);
        Repository.Git(null, "rev-list", "--parents", "-1", "HEAD").Trim().Split(' ').Should().HaveCount(3);
    }

    [Fact]
    public async Task Merge_uses_the_given_message()
    {
        var lane = Repository.AddWorktree("lane", "feature");
        Repository.WriteFile("feature.txt", "f\n", lane).CommitAll("Feature", lane);

        await Repo.MergeAsync(new GitMergeRequest("feature", GitMergeMode.NoFastForward) { Message = "Merge feature into main" }, Token);

        Repository.Git(null, "log", "-1", "--format=%s").Trim().Should().Be("Merge feature into main");
    }

    [Fact]
    public async Task Blockers()
    {
        Repository.CreateBranch("feature");
        (await Repo.CheckLocalMergeAsync("main", "feature", Token)).Blocker.Should().Be(GitLocalMergeBlocker.NothingToMerge);

        Repository.WriteFile("base.txt", "b\n").CommitAll("Base moved");
        var lane = Repository.AddWorktree("lane", "behind", "HEAD~1");
        Repository.WriteFile("lane.txt", "l\n", lane).CommitAll("Lane", lane);
        (await Repo.CheckLocalMergeAsync("main", "behind", Token)).Blocker.Should().Be(GitLocalMergeBlocker.BehindBase);

        Repository.WriteFile("dirty.txt", "d\n");
        Repository.Git(null, "add", "dirty.txt");
        (await Repo.CheckLocalMergeAsync("main", "behind", Token)).Blocker.Should().Be(GitLocalMergeBlocker.CheckoutDirty);

        (await Repo.CheckLocalMergeAsync("develop", "behind", Token)).Blocker.Should().Be(GitLocalMergeBlocker.CheckoutNotOnBase);
    }

    [Fact]
    public async Task Operation_in_progress_blocks()
    {
        Repository.WithMergeInProgress();

        (await Repo.CheckLocalMergeAsync("main", "conflicting", Token)).Blocker.Should().Be(GitLocalMergeBlocker.OperationInProgress);
    }

    [Fact]
    public async Task Lane_and_main_paths_share_one_lock()
    {
        var lane = Repository.AddWorktree("lane", "feature");
        Repository.WriteFile("a.txt", "a\n");
        Repository.WriteFile("b.txt", "b\n", lane);

        await Task.WhenAll(
            Repo.CommitAsync(new GitCommitRequest("Main", []), Token),
            Git.In(lane).CommitAsync(new GitCommitRequest("Lane", []), Token));

        Repository.Git(null, "log", "-1", "--format=%s", "feature").Trim().Should().Be("Lane");
        Repository.Git(null, "log", "-1", "--format=%s", "main").Trim().Should().Be("Main");
    }
}
