namespace Laneforge.Core.UnitTests.Tests.Git;

public sealed class GitWorktreeManagerTests
{
    private readonly GitWorktreeManager _manager = TestPlatform.WorktreeManager();
    private readonly GitRepositoryReader _reader = TestPlatform.GitReader();

    [Fact]
    public async Task CreateAsync_Should_CreateWorktreeOnNewBranch_When_ParentFolderIsMissing()
    {
        using var repository = GitTestRepository.Create();
        var worktreePath = Path.Combine(repository.RootPath, "laneforge", "worktrees", "repo", "agent-one");

        var createdPath = await _manager.CreateAsync(repository.Path, worktreePath, "lf/agent-one", "main", CancellationToken.None);

        File.Exists(Path.Combine(createdPath, "src", "App.cs")).Should().BeTrue();
        var worktrees = await _reader.GetWorktreesAsync(repository.Path, CancellationToken.None);
        worktrees.Should().ContainSingle(worktree => worktree.Path == createdPath)
            .Which.Branch.Should().Be("lf/agent-one");
    }

    [Fact]
    public async Task CreateAsync_Should_ThrowGitCommandException_When_BranchAlreadyExists()
    {
        using var repository = GitTestRepository.Create();
        repository.CreateBranch("lf/taken");
        var worktreePath = Path.Combine(repository.RootPath, "worktrees", "taken");

        var act = () => _manager.CreateAsync(repository.Path, worktreePath, "lf/taken", "main", CancellationToken.None);

        await act.Should().ThrowAsync<GitCommandException>();
    }

    [Fact]
    public async Task RemoveAsync_Should_RemoveWorktreeAndKeepBranch_When_WorktreeIsClean()
    {
        using var repository = GitTestRepository.Create();
        var worktreePath = repository.AddWorktree("clean", "lf/clean");

        await _manager.RemoveAsync(repository.Path, worktreePath, force: false, CancellationToken.None);

        Directory.Exists(worktreePath).Should().BeFalse();
        (await _reader.GetWorktreesAsync(repository.Path, CancellationToken.None)).Should().ContainSingle();
        (await _reader.FindBranchCommitAsync(repository.Path, "lf/clean", CancellationToken.None)).Should().NotBeNull();
    }

    [Fact]
    public async Task RemoveAsync_Should_FailWithoutForceAndSucceedWithForce_When_WorktreeIsDirty()
    {
        using var repository = GitTestRepository.Create();
        var worktreePath = repository.AddWorktree("dirty", "lf/dirty");
        repository.WriteFile("src/App.cs", "class App { int z; }\n", worktreePath);

        var act = () => _manager.RemoveAsync(repository.Path, worktreePath, force: false, CancellationToken.None);

        await act.Should().ThrowAsync<GitCommandException>();
        Directory.Exists(worktreePath).Should().BeTrue();

        await _manager.RemoveAsync(repository.Path, worktreePath, force: true, CancellationToken.None);

        Directory.Exists(worktreePath).Should().BeFalse();
    }

    [Fact]
    public async Task DeleteBranchAsync_Should_RefuseUnmergedBranchUnlessForced_When_BranchHasCommits()
    {
        using var repository = GitTestRepository.Create();
        var worktreePath = repository.AddWorktree("work", "lf/work");
        repository.WriteFile("work.txt", "work\n", worktreePath);
        repository.CommitAll("Unmerged work", worktreePath);
        await _manager.RemoveAsync(repository.Path, worktreePath, force: false, CancellationToken.None);

        var act = () => _manager.DeleteBranchAsync(repository.Path, "lf/work", force: false, CancellationToken.None);

        await act.Should().ThrowAsync<GitCommandException>();

        await _manager.DeleteBranchAsync(repository.Path, "lf/work", force: true, CancellationToken.None);

        (await _reader.FindBranchCommitAsync(repository.Path, "lf/work", CancellationToken.None)).Should().BeNull();
    }

    [Fact]
    public async Task PruneAsync_Should_ForgetWorktree_When_FolderWasDeletedByHand()
    {
        using var repository = GitTestRepository.Create();
        var worktreePath = repository.AddWorktree("gone", "lf/gone");
        Directory.Delete(worktreePath, recursive: true);

        await _manager.PruneAsync(repository.Path, CancellationToken.None);

        (await _reader.GetWorktreesAsync(repository.Path, CancellationToken.None))
            .Should().ContainSingle().Which.IsMain.Should().BeTrue();
    }
}
