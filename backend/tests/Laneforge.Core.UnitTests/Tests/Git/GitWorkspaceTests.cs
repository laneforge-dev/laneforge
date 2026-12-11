namespace Laneforge.Core.UnitTests.Tests.Git;

public sealed class GitWorkspaceTests
{
    private readonly GitWorkspace _workspace = new(new IsolatedGitCommandRunner(TestPlatform.GitRunner()), TestPlatform.PathRules);

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task GetStatusAsync_Should_ReportBaseDivergenceAndUncommittedFiles()
    {
        using var repository = GitTestRepository.Create();
        var lane = repository.AddWorktree("lane", "lf/lane");
        repository.WriteFile("lane.txt", "lane\n", lane);
        repository.CommitAll("Lane work", lane);
        repository.WriteFile("main.txt", "main\n");
        repository.CommitAll("Main work");
        repository.WriteFile("src/App.cs", "class App { }\n", lane);
        repository.WriteFile("notes.md", "draft\n", lane);

        var status = await _workspace.GetStatusAsync(lane, "main", Token);

        status.Branch.Should().Be("lf/lane");
        status.AheadOfBase.Should().Be(1);
        status.BehindBase.Should().Be(1);
        status.Upstream.Should().BeNull();
        status.OriginUrl.Should().BeNull();
        status.Operation.Should().Be(GitOperationKind.None);
        status.UncommittedFiles.Select(file => file.Path).Should().BeEquivalentTo("src/App.cs", "notes.md");
        status.CommitSubjects.Should().Equal("Lane work");
    }

    [Fact]
    public async Task CommitAsync_Should_CommitOnlySelectedFiles()
    {
        using var repository = GitTestRepository.Create();
        var lane = repository.AddWorktree("lane", "lf/lane");
        repository.WriteFile("src/App.cs", "class App { }\n", lane);
        repository.WriteFile("keep.md", "not yet\n", lane);
        repository.DeleteFile("README.md", lane);

        var result = await _workspace.CommitAsync(lane, "Change app\n\nWith body", ["src/App.cs", "README.md"], Token);

        result.Outcome.Should().Be(GitOperationOutcome.Succeeded);
        repository.Git(lane, "log", "-1", "--format=%B").Trim().Should().Be("Change app\n\nWith body");
        repository.Git(lane, "show", "--name-status", "--format=", "HEAD").Should().Contain("src/App.cs").And.Contain("README.md");
        var status = await _workspace.GetStatusAsync(lane, "main", Token);
        status.UncommittedFiles.Select(file => file.Path).Should().Equal("keep.md");
    }

    [Fact]
    public async Task CommitAsync_Should_ReturnHookOutputAndCommitNothing_When_PreCommitHookFails()
    {
        using var repository = GitTestRepository.Create();
        var lane = repository.AddWorktree("lane", "lf/lane");
        repository.WriteHook("pre-commit", "#!/bin/sh\necho 'lint failed: trailing spaces' >&2\nexit 1\n");
        repository.WriteFile("src/App.cs", "class App { }\n", lane);
        var head = repository.Git(lane, "rev-parse", "HEAD").Trim();

        var result = await _workspace.CommitAsync(lane, "Change app", ["src/App.cs"], Token);

        result.Outcome.Should().Be(GitOperationOutcome.Failed);
        result.Output.Should().Contain("lint failed: trailing spaces");
        repository.Git(lane, "rev-parse", "HEAD").Trim().Should().Be(head);
    }

    [Fact]
    public async Task DiscardAsync_Should_RestoreTrackedFilesAndDeleteNewFiles()
    {
        using var repository = GitTestRepository.Create();
        var lane = repository.AddWorktree("lane", "lf/lane");
        repository.WriteFile("src/App.cs", "class Changed { }\n", lane);
        repository.WriteFile("new.txt", "new\n", lane);
        repository.Git(lane, "add", "new.txt");
        repository.WriteFile("untouched.txt", "stay\n", lane);

        var result = await _workspace.DiscardAsync(lane, ["src/App.cs", "new.txt"], Token);

        result.Outcome.Should().Be(GitOperationOutcome.Succeeded);
        File.ReadAllText(Path.Combine(lane, "src", "App.cs")).Should().Be("class App {}\n");
        File.Exists(Path.Combine(lane, "new.txt")).Should().BeFalse();
        File.Exists(Path.Combine(lane, "untouched.txt")).Should().BeTrue();
    }

    [Fact]
    public async Task DiscardAsync_Should_RejectPathsOutsideTheWorktree()
    {
        using var repository = GitTestRepository.Create();
        var lane = repository.AddWorktree("lane", "lf/lane");

        var result = await _workspace.DiscardAsync(lane, ["../repo/README.md"], Token);

        result.Outcome.Should().Be(GitOperationOutcome.Failed);
        File.Exists(Path.Combine(repository.Path, "README.md")).Should().BeTrue();
    }

    [Fact]
    public async Task PushAsync_Should_SetUpstreamOnFirstPush()
    {
        using var repository = GitTestRepository.Create();
        repository.AddOrigin();
        var lane = repository.AddWorktree("lane", "lf/lane");
        repository.WriteFile("lane.txt", "lane\n", lane);
        repository.CommitAll("Lane work", lane);

        var result = await _workspace.PushAsync(lane, "lf/lane", Token);

        result.Outcome.Should().Be(GitOperationOutcome.Succeeded);
        var status = await _workspace.GetStatusAsync(lane, "main", Token);
        status.Upstream.Should().Be("origin/lf/lane");
        status.AheadOfUpstream.Should().Be(0);
        status.OriginUrl.Should().NotBeNull();
    }

    [Fact]
    public async Task PullAsync_Should_Merge_When_PullSettingsAreUnset()
    {
        using var repository = GitTestRepository.Create();
        var lane = await DivergedLaneAsync(repository);

        var result = await _workspace.PullAsync(lane, keepConflicts: false, Token);

        result.Outcome.Should().Be(GitOperationOutcome.Succeeded);
        repository.Git(lane, "rev-list", "--parents", "-n", "1", "HEAD").Trim().Split(' ').Should().HaveCount(3);
        File.Exists(Path.Combine(lane, "remote.txt")).Should().BeTrue();
    }

    [Fact]
    public async Task PullAsync_Should_Rebase_When_PullRebaseIsConfigured()
    {
        using var repository = GitTestRepository.Create();
        var lane = await DivergedLaneAsync(repository);
        repository.Git(lane, "config", "pull.rebase", "true");

        var result = await _workspace.PullAsync(lane, keepConflicts: false, Token);

        result.Outcome.Should().Be(GitOperationOutcome.Succeeded);
        repository.Git(lane, "rev-list", "--parents", "-n", "1", "HEAD").Trim().Split(' ').Should().HaveCount(2);
        repository.Git(lane, "log", "-1", "--format=%s", "HEAD~1").Trim().Should().Be("Remote work");
    }

    [Fact]
    public async Task PullAsync_Should_AbortAndListFiles_When_PullConflicts()
    {
        using var repository = GitTestRepository.Create();
        var lane = await DivergedLaneAsync(repository, conflicting: true);
        var head = repository.Git(lane, "rev-parse", "HEAD").Trim();

        var result = await _workspace.PullAsync(lane, keepConflicts: false, Token);

        result.Outcome.Should().Be(GitOperationOutcome.Conflict);
        result.ConflictedFiles.Should().Equal("shared.txt");
        result.ConflictsKept.Should().BeFalse();
        repository.Git(lane, "rev-parse", "HEAD").Trim().Should().Be(head);
        (await _workspace.GetStatusAsync(lane, "main", Token)).Operation.Should().Be(GitOperationKind.None);
    }

    [Fact]
    public async Task MergeAsync_Should_AbortAndListFiles_When_BaseConflicts()
    {
        using var repository = GitTestRepository.Create();
        var lane = ConflictingLane(repository);

        var result = await _workspace.MergeAsync(lane, "main", keepConflicts: false, Token);

        result.Outcome.Should().Be(GitOperationOutcome.Conflict);
        result.ConflictedFiles.Should().Equal("src/App.cs");
        var status = await _workspace.GetStatusAsync(lane, "main", Token);
        status.Operation.Should().Be(GitOperationKind.None);
        status.UncommittedFiles.Should().BeEmpty();
        status.BehindBase.Should().Be(1);
    }

    [Fact]
    public async Task ContinueAsync_Should_FinishKeptMerge_OnceMarkersAreGone()
    {
        using var repository = GitTestRepository.Create();
        var lane = ConflictingLane(repository);

        var merge = await _workspace.MergeAsync(lane, "main", keepConflicts: true, Token);

        merge.Outcome.Should().Be(GitOperationOutcome.Conflict);
        merge.ConflictsKept.Should().BeTrue();
        var inProgress = await _workspace.GetStatusAsync(lane, "main", Token);
        inProgress.Operation.Should().Be(GitOperationKind.Merge);
        inProgress.ConflictedFiles.Should().Equal("src/App.cs");
        inProgress.ConflictMarkersRemain.Should().BeTrue();
        (await _workspace.ContinueAsync(lane, Token)).Outcome.Should().Be(GitOperationOutcome.Conflict);

        repository.WriteFile("src/App.cs", "class Resolved {}\n", lane);
        var finished = await _workspace.ContinueAsync(lane, Token);

        finished.Outcome.Should().Be(GitOperationOutcome.Succeeded);
        var status = await _workspace.GetStatusAsync(lane, "main", Token);
        status.Operation.Should().Be(GitOperationKind.None);
        status.BehindBase.Should().Be(0);
        File.ReadAllText(Path.Combine(lane, "src", "App.cs")).Should().Be("class Resolved {}\n");
    }

    [Fact]
    public async Task AbortAsync_Should_RestoreTheLane_When_MergeWasKept()
    {
        using var repository = GitTestRepository.Create();
        var lane = ConflictingLane(repository);
        await _workspace.MergeAsync(lane, "main", keepConflicts: true, Token);

        var result = await _workspace.AbortAsync(lane, Token);

        result.Outcome.Should().Be(GitOperationOutcome.Succeeded);
        File.ReadAllText(Path.Combine(lane, "src", "App.cs")).Should().Be("class Lane {}\n");
        (await _workspace.GetStatusAsync(lane, "main", Token)).Operation.Should().Be(GitOperationKind.None);
    }

    [Fact]
    public async Task MergeIntoCheckoutAsync_Should_MergeTheLaneIntoBase_When_LaneIsUpToDate()
    {
        using var repository = GitTestRepository.Create();
        var lane = repository.AddWorktree("lane", "lf/lane");
        repository.WriteFile("lane.txt", "lane\n", lane);
        repository.CommitAll("Lane work", lane);

        var result = await _workspace.MergeIntoCheckoutAsync(repository.Path, "main", "lf/lane", Token);

        result.Outcome.Should().Be(GitOperationOutcome.Succeeded);
        File.Exists(Path.Combine(repository.Path, "lane.txt")).Should().BeTrue();
        repository.Git(null, "rev-list", "--parents", "-n", "1", "HEAD").Trim().Split(' ').Should().HaveCount(3);
    }

    [Fact]
    public async Task MergeIntoCheckoutAsync_Should_RefuseWithoutTouchingMain_When_LaneIsBehind()
    {
        using var repository = GitTestRepository.Create();
        var lane = ConflictingLane(repository);
        var head = repository.Git(null, "rev-parse", "HEAD").Trim();

        var result = await _workspace.MergeIntoCheckoutAsync(repository.Path, "main", "lf/lane", Token);

        result.Outcome.Should().Be(GitOperationOutcome.Failed);
        result.Output.Should().Contain("behind");
        repository.Git(null, "rev-parse", "HEAD").Trim().Should().Be(head);
        repository.Git(null, "status", "--porcelain").Should().BeEmpty();
        (await _workspace.GetStatusAsync(repository.Path, "main", Token)).Operation.Should().Be(GitOperationKind.None);
        lane.Should().NotBeEmpty();
    }

    [Fact]
    public async Task FindLocalMergeBlockerAsync_Should_Block_When_MainCheckoutHasChanges()
    {
        using var repository = GitTestRepository.Create();
        var lane = repository.AddWorktree("lane", "lf/lane");
        repository.WriteFile("lane.txt", "lane\n", lane);
        repository.CommitAll("Lane work", lane);
        repository.WriteFile("README.md", "# Dirty\n");

        var blocker = await _workspace.FindLocalMergeBlockerAsync(repository.Path, "main", "lf/lane", Token);

        blocker.Should().Contain("uncommitted changes");
    }

    private static string ConflictingLane(GitTestRepository repository)
    {
        var lane = repository.AddWorktree("lane", "lf/lane");
        repository.WriteFile("src/App.cs", "class Lane {}\n", lane);
        repository.CommitAll("Lane work", lane);
        repository.WriteFile("src/App.cs", "class Main {}\n");
        repository.CommitAll("Main work");
        return lane;
    }

    private async Task<string> DivergedLaneAsync(GitTestRepository repository, bool conflicting = false)
    {
        repository.AddOrigin();
        var lane = repository.AddWorktree("lane", "lf/lane");
        repository.WriteFile("shared.txt", "base\n", lane);
        repository.CommitAll("Shared file", lane);
        (await _workspace.PushAsync(lane, "lf/lane", Token)).Outcome.Should().Be(GitOperationOutcome.Succeeded);

        var other = repository.Clone("other");
        repository.Git(other, "checkout", "--quiet", "lf/lane");
        repository.WriteFile(conflicting ? "shared.txt" : "remote.txt", "remote\n", other);
        repository.CommitAll("Remote work", other);
        repository.Git(other, "push", "--quiet", "origin", "lf/lane");

        repository.WriteFile(conflicting ? "shared.txt" : "local.txt", "local\n", lane);
        repository.CommitAll("Local work", lane);
        return lane;
    }
}
