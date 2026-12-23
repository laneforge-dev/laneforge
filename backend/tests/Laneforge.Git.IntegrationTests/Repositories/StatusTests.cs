namespace Laneforge.Git.IntegrationTests.Repositories;

public sealed class StatusTests : GitTestBase
{
    [Fact]
    public async Task Reports_base_divergence_and_uncommitted_files()
    {
        var lane = Repository.AddWorktree("lane", "feature");
        Repository.WriteFile("feature.txt", "x\n", lane).CommitAll("Feature", lane);
        Repository.WriteFile("dirty.txt", "x\n", lane);

        var status = await Git.In(lane).StatusAsync(new GitStatusOptions("main"), Token);

        status.Branch.Should().Be("feature");
        status.Base.Should().Be(new GitDivergence(0, 1));
        status.Uncommitted.Should().ContainSingle(file => file.Path == "dirty.txt" && file.Kind == GitChangeKind.Added);
        status.CommitSubjects.Should().Equal("Feature");
        status.Operation.Should().Be(GitOperationKind.None);
        status.OriginUrl.Should().BeNull();
    }

    [Fact]
    public async Task Reports_upstream_divergence()
    {
        Repository.AddOrigin();
        Repository.WriteFile("ahead.txt", "x\n").CommitAll("Ahead");

        var status = await Repo.StatusAsync(new GitStatusOptions(null), Token);

        status.Upstream.Should().Be(new GitUpstream("origin/main", new GitDivergence(0, 1)));
        status.OriginUrl.Should().NotBeNull();
    }

    [Fact]
    public async Task Reports_merge_in_progress_with_markers()
    {
        Repository.WithMergeInProgress("conflict.txt");

        var status = await Repo.StatusAsync(new GitStatusOptions(null), Token);

        status.Operation.Should().Be(GitOperationKind.Merge);
        status.ConflictedFiles.Should().Equal("conflict.txt");
        status.ConflictMarkersRemain.Should().BeTrue();
    }

    [Fact]
    public async Task Reports_detached_head()
    {
        Repository.Git(null, "checkout", "--quiet", "--detach", "HEAD");

        var status = await Repo.StatusAsync(new GitStatusOptions(null), Token);

        status.Branch.Should().BeNull();
        status.HeadCommit.Should().Be(Repository.Head());
    }

    [Fact]
    public async Task Missing_base_degrades_to_null()
    {
        var status = await Repo.StatusAsync(new GitStatusOptions("missing-base"), Token);

        status.Base.Should().BeNull();
        status.CommitSubjects.Should().BeEmpty();
    }
}
