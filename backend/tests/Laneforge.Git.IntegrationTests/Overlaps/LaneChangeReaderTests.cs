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
    [Fact]
    public async Task A_merge_in_progress_reports_the_operation_and_conflicted_files()
    {
        var lane = Repository.AddWorktree("lane", "feature");
        Repository.WriteFile("README.md", "lane\n", lane).CommitAll("Lane", lane);
        Repository.WriteFile("README.md", "main\n").CommitAll("Main");
        Repository.TryGit(lane, "merge", "--no-edit", "main");

        var changes = await Harness.Radar.ReadLaneAsync(new RadarLaneQuery("k", "feature", Repository.Path, Repository.Head(), Repository.Head(lane), lane), Token);

        changes.Operation.Should().Be(GitOperationKind.Merge);
        changes.ConflictCount.Should().Be(1);
    }

    [Fact]
    public async Task Base_conflicts_list_the_files_a_merge_would_conflict_on_without_touching_the_worktree()
    {
        var lane = Repository.AddWorktree("lane", "feature");
        Repository.WriteFile("README.md", "lane\n", lane).CommitAll("Lane", lane);
        Repository.WriteFile("README.md", "main\n").CommitAll("Main");
        var laneHead = Repository.Head(lane);

        var files = await Harness.Radar.ReadBaseConflictsAsync(Repository.Path, Repository.Head(), laneHead, Token);

        files.Should().Equal("README.md");
        Repository.Head(lane).Should().Be(laneHead);
        File.ReadAllText(Path.Combine(lane, "README.md")).Should().Be("lane\n");
        File.Exists(Path.Combine(lane, ".git")).Should().BeTrue();
        (await Harness.Radar.ReadLaneAsync(new RadarLaneQuery("k", "feature", Repository.Path, Repository.Head(), laneHead, lane), Token)).Operation.Should().Be(GitOperationKind.None);
    }

    [Fact]
    public async Task A_lane_that_merges_cleanly_has_no_base_conflicts()
    {
        var lane = Repository.AddWorktree("lane", "feature");
        Repository.WriteFile("lane.txt", "lane\n", lane).CommitAll("Lane", lane);
        Repository.WriteFile("main.txt", "main\n").CommitAll("Main");

        var files = await Harness.Radar.ReadBaseConflictsAsync(Repository.Path, Repository.Head(), Repository.Head(lane), Token);

        files.Should().BeEmpty();
    }

    [Fact]
    public async Task A_settled_lane_reports_no_operation()
    {
        var baseCommit = Repository.Head();
        var lane = Repository.AddWorktree("lane", "feature");
        Repository.WriteFile("README.md", "lane\n", lane);

        var changes = await Harness.Radar.ReadLaneAsync(new RadarLaneQuery("k", "feature", Repository.Path, baseCommit, Repository.Head(lane), lane), Token);

        changes.Operation.Should().Be(GitOperationKind.None);
        changes.ConflictCount.Should().Be(0);
    }
}
