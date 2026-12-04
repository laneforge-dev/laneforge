namespace Laneforge.Core.UnitTests.Tests.Radar;

public sealed class ConflictRadarAnalyzerTests : IDisposable
{
    private readonly GitTestRepository _git = GitTestRepository.Create();
    private readonly ConflictRadarAnalyzer _analyzer = new(TestPlatform.GitReader(), TimeProvider.System, TestPlatform.PathRules);

    public void Dispose() => _git.Dispose();

    [Fact]
    public async Task AnalyzeAsync_Should_ReportOverlap_When_TwoBranchesChangeTheSameFile()
    {
        _git.CreateBranch("feature/a");
        _git.CreateBranch("feature/b");
        CommitOnBranch("feature/a", "src/App.cs", "class App { int A; }\n");
        CommitOnBranch("feature/b", "src/App.cs", "class App { int B; }\n");

        var snapshot = await AnalyzeAsync();

        snapshot.Error.Should().BeNull();
        snapshot.Lanes.Select(lane => lane.Id).Should().Equal("branch:feature/a", "branch:feature/b");
        var overlap = snapshot.Overlaps.Should().ContainSingle().Subject;
        overlap.Path.Should().Be("src/App.cs");
        overlap.Lanes.Should().BeEquivalentTo(
            [
                new OverlapLane("branch:feature/a", "feature/a", FileChangeKind.Modified, true, false),
                new OverlapLane("branch:feature/b", "feature/b", FileChangeKind.Modified, true, false)
            ],
            options => options.WithStrictOrdering());
    }

    [Fact]
    public async Task AnalyzeAsync_Should_ReportNoOverlap_When_BranchesChangeDifferentFiles()
    {
        _git.CreateBranch("feature/a");
        _git.CreateBranch("feature/b");
        CommitOnBranch("feature/a", "src/A.cs", "class A {}\n");
        CommitOnBranch("feature/b", "src/B.cs", "class B {}\n");

        var snapshot = await AnalyzeAsync();

        snapshot.Overlaps.Should().BeEmpty();
        Lane(snapshot, "branch:feature/a").ChangedFiles.Should().ContainSingle()
            .Which.Should().Be(new ChangedFile("src/A.cs", FileChangeKind.Added, true, false, 1, 0));
        Lane(snapshot, "branch:feature/a").AheadBy.Should().Be(1);
    }

    [Fact]
    public async Task AnalyzeAsync_Should_ReportOverlap_When_AgentWorktreeEditsFileCommittedOnBranch()
    {
        _git.CreateBranch("feature/human");
        CommitOnBranch("feature/human", "README.md", "# Human\n");
        var worktreePath = _git.AddWorktree("agent-1", "claude/agent-1", "main");
        _git.WriteFile("README.md", "# Agent\n", worktreePath);

        var snapshot = await AnalyzeAsync();

        var agentLane = Lane(snapshot, "branch:claude/agent-1");
        agentLane.Kind.Should().Be(LaneKind.Worktree);
        agentLane.WorktreePath.Should().Be(worktreePath);
        agentLane.IsMainWorktree.Should().BeFalse();
        agentLane.HasUncommittedChanges.Should().BeTrue();
        agentLane.AheadBy.Should().Be(0);

        var overlap = snapshot.Overlaps.Should().ContainSingle().Subject;
        overlap.Path.Should().Be("README.md");
        overlap.Lanes.Select(lane => (lane.LaneId, lane.Committed, lane.Uncommitted)).Should().Equal(
            ("branch:claude/agent-1", false, true),
            ("branch:feature/human", true, false));
    }

    [Fact]
    public async Task AnalyzeAsync_Should_SortThreeLaneOverlapsFirst_When_OverlapsHaveDifferentSizes()
    {
        foreach (var branch in new[] { "a", "b", "c" })
        {
            _git.CreateBranch(branch);
            CommitOnBranch(branch, "src/App.cs", $"class App {{ int {branch.ToUpperInvariant()}; }}\n");
        }

        _git.Checkout("a");
        _git.WriteFile("README.md", "# A\n");
        _git.CommitAll("a readme");
        _git.Checkout("b");
        _git.WriteFile("README.md", "# B\n");
        _git.CommitAll("b readme");
        _git.Checkout("main");

        var snapshot = await AnalyzeAsync();

        snapshot.Overlaps.Select(overlap => (overlap.Path, overlap.Lanes.Count)).Should().Equal(
            ("src/App.cs", 3),
            ("README.md", 2));
    }

    [Fact]
    public async Task AnalyzeAsync_Should_ReportChangeKind_When_WorktreeHasUntrackedAndDeletedFiles()
    {
        var worktreePath = _git.AddWorktree("agent-2", "claude/agent-2");
        _git.WriteFile("docs/new.md", "new\n", worktreePath);
        _git.DeleteFile("src/App.cs", worktreePath);

        var snapshot = await AnalyzeAsync();

        Lane(snapshot, "branch:claude/agent-2").ChangedFiles.Should().Equal(
            new ChangedFile("docs/new.md", FileChangeKind.Added, false, true, 1, 0),
            new ChangedFile("src/App.cs", FileChangeKind.Deleted, false, true, 0, 1));
    }

    [Fact]
    public async Task AnalyzeAsync_Should_KeepAdded_When_CommittedNewFileIsEditedFurther()
    {
        var worktreePath = _git.AddWorktree("agent-3", "claude/agent-3");
        _git.WriteFile("src/New.cs", "class New {}\n", worktreePath);
        _git.CommitAll("add New", worktreePath);
        _git.WriteFile("src/New.cs", "class New { int X; }\n", worktreePath);

        var snapshot = await AnalyzeAsync();

        Lane(snapshot, "branch:claude/agent-3").ChangedFiles.Should().Equal(
            new ChangedFile("src/New.cs", FileChangeKind.Added, true, true, 1, 0));
    }

    [Fact]
    public async Task AnalyzeAsync_Should_ListBaseBranchOnlyWithUncommittedWork_When_MainWorktreeChanges()
    {
        var cleanSnapshot = await AnalyzeAsync();
        cleanSnapshot.Lanes.Should().BeEmpty();

        _git.WriteFile("src/App.cs", "class App { int Main; }\n");
        var dirtySnapshot = await AnalyzeAsync();

        var mainLane = dirtySnapshot.Lanes.Should().ContainSingle().Subject;
        mainLane.Id.Should().Be("branch:main");
        mainLane.IsMainWorktree.Should().BeTrue();
        mainLane.WorktreePath.Should().Be(_git.Path);
        mainLane.ChangedFiles.Should().Equal(new ChangedFile("src/App.cs", FileChangeKind.Modified, false, true, 1, 1));
    }

    [Fact]
    public async Task AnalyzeAsync_Should_IgnoreBaseCommits_When_BaseMovedOnAfterBranching()
    {
        _git.CreateBranch("feature/a");
        CommitOnBranch("feature/a", "src/A.cs", "class A {}\n");
        _git.WriteFile("src/App.cs", "class App { int OnMain; }\n");
        _git.CommitAll("main moves on");

        var snapshot = await AnalyzeAsync();

        var lane = Lane(snapshot, "branch:feature/a");
        lane.ChangedFiles.Select(file => file.Path).Should().Equal("src/A.cs");
        lane.AheadBy.Should().Be(1);
        lane.BehindBy.Should().Be(1);
    }

    [Fact]
    public async Task AnalyzeAsync_Should_NameLaneAfterFolder_When_WorktreeIsDetached()
    {
        var worktreePath = _git.AddDetachedWorktree("review-copy");
        _git.WriteFile("src/App.cs", "class App { int Review; }\n", worktreePath);

        var snapshot = await AnalyzeAsync();

        var lane = snapshot.Lanes.Should().ContainSingle().Subject;
        lane.Id.Should().Be($"worktree:{worktreePath}");
        lane.Name.Should().Be("review-copy");
        lane.Branch.Should().BeNull();
        lane.Kind.Should().Be(LaneKind.Worktree);
    }

    [Fact]
    public async Task AnalyzeAsync_Should_IgnoreNestedWorktreeFolders_When_WorktreesLiveInsideTheRepository()
    {
        var nestedPath = _git.AddNestedWorktree(".claude/worktrees/agent-1", "claude/agent-1");
        _git.WriteFile("src/App.cs", "class App { int Agent; }\n", nestedPath);

        var snapshot = await AnalyzeAsync();

        snapshot.Lanes.Select(lane => lane.Id).Should().Equal("branch:claude/agent-1");
        snapshot.Lanes[0].ChangedFiles.Select(file => file.Path).Should().Equal("src/App.cs");
    }

    [Fact]
    public async Task AnalyzeAsync_Should_StillReportMainWorktreeWork_When_NestedWorktreesExist()
    {
        _git.AddNestedWorktree(".claude/worktrees/agent-1", "claude/agent-1");
        _git.WriteFile(".claude/settings.json", "{}\n");

        var snapshot = await AnalyzeAsync();

        Lane(snapshot, "branch:main").ChangedFiles.Select(file => file.Path).Should().Equal(".claude/settings.json");
    }

    [Fact]
    public async Task AnalyzeAsync_Should_ReportNoChangedFiles_When_BranchIsMerged()
    {
        _git.CreateBranch("feature/done");
        CommitOnBranch("feature/done", "src/Done.cs", "class Done {}\n");
        _git.Git(null, "merge", "--quiet", "--no-ff", "--no-edit", "feature/done");

        var snapshot = await AnalyzeAsync();

        var lane = Lane(snapshot, "branch:feature/done");
        lane.ChangedFiles.Should().BeEmpty();
        lane.AheadBy.Should().Be(0);
    }

    [Fact]
    public async Task AnalyzeAsync_Should_ReturnSnapshotWithError_When_RepositoryFolderIsDeleted()
    {
        var repository = new RadarRepository(Guid.NewGuid(), _git.Path, "main");
        _git.Dispose();

        var snapshot = await _analyzer.AnalyzeAsync(repository, TestContext.Current.CancellationToken);

        snapshot.Error.Should().NotBeNullOrEmpty();
        snapshot.Lanes.Should().BeEmpty();
    }

    [Fact]
    public async Task AnalyzeAsync_Should_ReportRiskAndLineCounts_When_LanesEditSameOrSeparateLines()
    {
        var lines = string.Join('\n', Enumerable.Range(1, 40).Select(index => $"line {index}")) + "\n";
        _git.WriteFile("src/Big.cs", lines);
        _git.CommitAll("big");
        _git.CreateBranch("feature/a");
        _git.CreateBranch("feature/b");
        _git.CreateBranch("feature/c");
        CommitOnBranch("feature/a", "src/Big.cs", lines.Replace("line 5\n", "line five\n", StringComparison.Ordinal));
        CommitOnBranch("feature/b", "src/Big.cs", lines.Replace("line 5\n", "line FIVE\n", StringComparison.Ordinal));
        CommitOnBranch("feature/c", "src/Big.cs", lines.Replace("line 30\n", "line thirty\n", StringComparison.Ordinal));

        var snapshot = await AnalyzeAsync();

        var overlap = snapshot.Overlaps.Should().ContainSingle().Subject;
        overlap.Risk.Should().Be(OverlapRisk.High);
        overlap.Summary.Should().Be("feature/a and feature/b edit line 5");
        Lane(snapshot, "branch:feature/c").ChangedFiles.Should().Equal(
            new ChangedFile("src/Big.cs", FileChangeKind.Modified, true, false, 1, 1));
    }

    [Fact]
    public async Task AnalyzeAsync_Should_ReportLowRisk_When_LanesEditSeparateLines()
    {
        var lines = string.Join('\n', Enumerable.Range(1, 40).Select(index => $"line {index}")) + "\n";
        _git.WriteFile("src/Big.cs", lines);
        _git.CommitAll("big");
        _git.CreateBranch("feature/a");
        _git.CreateBranch("feature/c");
        CommitOnBranch("feature/a", "src/Big.cs", lines.Replace("line 5\n", "line five\n", StringComparison.Ordinal));
        CommitOnBranch("feature/c", "src/Big.cs", lines.Replace("line 30\n", "line thirty\n", StringComparison.Ordinal));

        var snapshot = await AnalyzeAsync();

        var overlap = snapshot.Overlaps.Should().ContainSingle().Subject;
        overlap.Risk.Should().Be(OverlapRisk.Low);
        overlap.Summary.Should().Be("Separate edits: line 5, line 30");
    }

    private void CommitOnBranch(string branch, string relativePath, string content)
    {
        _git.Checkout(branch);
        _git.WriteFile(relativePath, content);
        _git.CommitAll($"{branch}: {relativePath}");
        _git.Checkout("main");
    }

    private Task<RadarSnapshot> AnalyzeAsync() =>
        _analyzer.AnalyzeAsync(
            new RadarRepository(Guid.NewGuid(), _git.Path, "main"),
            TestContext.Current.CancellationToken);

    private static Lane Lane(RadarSnapshot snapshot, string laneId) =>
        snapshot.Lanes.Should().ContainSingle(lane => lane.Id == laneId).Subject;
}
