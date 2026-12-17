namespace Laneforge.Git.IntegrationTests.Overlaps;

public sealed class LaneChangeReaderTests : GitTestBase
{
    [Fact]
    public async Task Committed_changes_with_key_passed_through()
    {
        var baseCommit = Repository.Head();
        var lane = Repository.AddWorktree("lane", "feature");
        Repository.WriteFile("README.md", "# Test\nmore\n", lane).CommitAll("Feature", lane);
        Harness.Processes.Reset();

        var changes = await Harness.Radar.ReadLaneAsync(new RadarLaneQuery("lane-key", "feature", Repository.Path, baseCommit, Repository.Head(lane), null), Token);

        changes.Key.Should().Be("lane-key");
        changes.DisplayName.Should().Be("feature");
        changes.MergeBase.Should().Be(baseCommit);
        changes.Divergence.Should().Be(new GitDivergence(0, 1));
        changes.HasUncommittedChanges.Should().BeFalse();
        changes.Files.Should().Equal(new RadarChangedFile("README.md", GitChangeKind.Modified, true, false, 1, 0));
        changes.Diffs["README.md"].Hunks.Should().Equal(new GitLineRange(1, 1, true));
        Harness.Processes.Count.Should().BeLessThanOrEqualTo(4);
    }

    [Fact]
    public async Task A_known_merge_base_is_not_read_again()
    {
        var baseCommit = Repository.Head();
        var lane = Repository.AddWorktree("lane", "feature");
        Repository.WriteFile("README.md", "# Test\nmore\n", lane).CommitAll("Feature", lane);
        Harness.Processes.Reset();

        var query = new RadarLaneQuery("k", "feature", Repository.Path, baseCommit, Repository.Head(lane), lane) { MergeBase = new RadarMergeBase(baseCommit) };
        var changes = await Harness.Radar.ReadLaneAsync(query, Token);

        changes.MergeBase.Should().Be(baseCommit);
        changes.Files.Select(file => file.Path).Should().Equal("README.md");
        Harness.Processes.Started.Should().NotContain("merge-base");
    }

    [Fact]
    public async Task Uncommitted_untracked_and_binary()
    {
        var baseCommit = Repository.Head();
        var lane = Repository.AddWorktree("lane", "feature");
        Repository.WriteFile("README.md", "changed\n", lane);
        Repository.WriteFile("new.txt", "a\nb\nc", lane);
        File.WriteAllBytes(Path.Combine(lane, "data.bin"), [1, 0, 1]);

        var changes = await Harness.Radar.ReadLaneAsync(new RadarLaneQuery("k", "feature", Repository.Path, baseCommit, Repository.Head(lane), lane), Token);

        changes.HasUncommittedChanges.Should().BeTrue();
        changes.Files.Single(file => file.Path == "new.txt").Should().Be(new RadarChangedFile("new.txt", GitChangeKind.Added, false, true, 3, 0));
        changes.Diffs["new.txt"].Hunks.Should().Equal(new GitLineRange(1, 3, false));
        changes.Diffs["data.bin"].IsBinary.Should().BeTrue();
        changes.Files.Single(file => file.Path == "README.md").Uncommitted.Should().BeTrue();
    }

    [Fact]
    public async Task Nested_worktrees_are_ignored()
    {
        var baseCommit = Repository.Head();
        Repository.AddNestedWorktree("nested", "nested");

        var changes = await Harness.Radar.ReadLaneAsync(new RadarLaneQuery("k", "main", Repository.Path, baseCommit, baseCommit, Repository.Path), Token);

        changes.Files.Should().NotContain(file => file.Path.StartsWith("nested", StringComparison.Ordinal));
    }
}
