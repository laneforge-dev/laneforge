namespace Laneforge.Core.UnitTests.Tests.Git;

public sealed class GitRepositoryReaderTests
{
    private readonly GitRepositoryReader _reader = TestPlatform.GitReader();

    [Fact]
    public async Task FindWorktreeRootAsync_Should_ReturnTopLevel_When_PathIsInsideRepository()
    {
        using var repository = GitTestRepository.Create();

        var root = await _reader.FindWorktreeRootAsync(Path.Combine(repository.Path, "src"), CancellationToken.None);

        root.Should().Be(repository.Path);
    }

    [Fact]
    public async Task FindWorktreeRootAsync_Should_ReturnNull_When_PathIsOutsideRepository()
    {
        var folder = Path.Combine(Path.GetTempPath(), "laneforge-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);

        try
        {
            var root = await _reader.FindWorktreeRootAsync(folder, CancellationToken.None);

            root.Should().BeNull();
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [Fact]
    public async Task FindWorktreeRootAsync_Should_PropagateGitFailure_When_RepositoryMetadataIsInvalid()
    {
        using var repository = GitTestRepository.Create();
        await File.WriteAllTextAsync(
            Path.Combine(repository.Path, ".git", "config"),
            "invalid config",
            CancellationToken.None);

        var read = () => _reader.FindWorktreeRootAsync(repository.Path, CancellationToken.None);

        await read.Should().ThrowAsync<GitCommandException>();
    }

    [Fact]
    public async Task GetWorktreesAsync_Should_ListMainLinkedDetachedAndPrunable_When_RepositoryHasWorktrees()
    {
        using var repository = GitTestRepository.Create();
        var agentPath = repository.AddWorktree("agent one", "lf/agent-one");
        var detachedPath = repository.AddDetachedWorktree("review");
        var gonePath = repository.AddWorktree("gone", "lf/gone");
        Directory.Delete(gonePath, recursive: true);

        var worktrees = await _reader.GetWorktreesAsync(repository.Path, CancellationToken.None);

        worktrees[0].Path.Should().Be(repository.Path);
        worktrees.Select(static worktree => (worktree.Path, worktree.Branch, worktree.IsMain, worktree.IsPrunable))
            .Should().BeEquivalentTo([
                (repository.Path, (string?)"main", true, false),
                (agentPath, "lf/agent-one", false, false),
                (detachedPath, (string?)null, false, false),
                (gonePath, "lf/gone", false, true)
            ]);
        worktrees.Should().OnlyContain(static worktree => worktree.HeadCommit.Length == 40);
    }

    [Fact]
    public async Task GetLocalBranchesAsync_Should_ListEveryBranchWithCommit_When_BranchesExist()
    {
        using var repository = GitTestRepository.Create();
        repository.CreateBranch("feature/x");
        var head = repository.Git(null, "rev-parse", "HEAD").Trim();

        var branches = await _reader.GetLocalBranchesAsync(repository.Path, CancellationToken.None);

        branches.Should().BeEquivalentTo([new GitBranch("feature/x", head), new GitBranch("main", head)]);
    }

    [Fact]
    public async Task FindBranchCommitAsync_Should_ReturnCommitOrNull_When_BranchExistsOrNot()
    {
        using var repository = GitTestRepository.Create();
        var head = repository.Git(null, "rev-parse", "HEAD").Trim();

        (await _reader.FindBranchCommitAsync(repository.Path, "main", CancellationToken.None)).Should().Be(head);
        (await _reader.FindBranchCommitAsync(repository.Path, "missing", CancellationToken.None)).Should().BeNull();
    }

    [Fact]
    public async Task FindBranchCommitAsync_Should_PropagateGitFailure_When_RepositoryIsInvalid()
    {
        var path = Path.Combine(Path.GetTempPath(), "laneforge-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(path);
        var read = () => _reader.FindBranchCommitAsync(path, "main", CancellationToken.None);

        try
        {
            await read.Should().ThrowAsync<GitCommandException>();
        }
        finally
        {
            Directory.Delete(path);
        }
    }

    [Fact]
    public async Task GetCommittedChangesAsync_Should_ListLaneChangesSinceMergeBase_When_BaseMovedOn()
    {
        using var repository = GitTestRepository.Create();
        var lanePath = repository.AddWorktree("lane", "lf/lane");
        repository.WriteFile("src/App.cs", "class App { int x; }\n", lanePath);
        repository.WriteFile("src/New.cs", "class New {}\n", lanePath);
        repository.DeleteFile("README.md", lanePath);
        repository.CommitAll("Lane work", lanePath);
        repository.WriteFile("docs/base.md", "base\n");
        repository.CommitAll("Base work");

        var changes = await _reader.GetCommittedChangesAsync(repository.Path, "main", "lf/lane", CancellationToken.None);

        changes.Should().BeEquivalentTo([
            new GitFileChange("README.md", FileChangeKind.Deleted),
            new GitFileChange("src/App.cs", FileChangeKind.Modified),
            new GitFileChange("src/New.cs", FileChangeKind.Added)
        ]);
    }

    [Fact]
    public async Task GetUncommittedChangesAsync_Should_ListStagedUnstagedUntrackedAndDeleted_When_WorktreeIsDirty()
    {
        using var repository = GitTestRepository.Create();
        repository.WriteFile("src/App.cs", "class App { int y; }\n");
        repository.WriteFile("src/Staged.cs", "class Staged {}\n");
        repository.Git(null, "add", "src/Staged.cs");
        repository.WriteFile("docs/Übersicht ä.md", "notes\n");
        repository.DeleteFile("README.md");

        var changes = await _reader.GetUncommittedChangesAsync(repository.Path, CancellationToken.None);

        changes.Should().BeEquivalentTo([
            new GitFileChange("README.md", FileChangeKind.Deleted),
            new GitFileChange("src/App.cs", FileChangeKind.Modified),
            new GitFileChange("src/Staged.cs", FileChangeKind.Added),
            new GitFileChange("docs/Übersicht ä.md", FileChangeKind.Added)
        ]);
    }

    [Fact]
    public async Task GetUncommittedChangesAsync_Should_ReturnEmpty_When_WorktreeIsClean()
    {
        using var repository = GitTestRepository.Create();

        var changes = await _reader.GetUncommittedChangesAsync(repository.Path, CancellationToken.None);

        changes.Should().BeEmpty();
    }

    [Fact]
    public async Task CountDivergenceAsync_Should_ReturnBehindAndAhead_When_BothBranchesHaveNewCommits()
    {
        using var repository = GitTestRepository.Create();
        var lanePath = repository.AddWorktree("lane", "lf/lane");
        repository.WriteFile("a.txt", "a\n", lanePath);
        repository.CommitAll("Lane one", lanePath);
        repository.WriteFile("b.txt", "b\n", lanePath);
        repository.CommitAll("Lane two", lanePath);
        repository.WriteFile("c.txt", "c\n");
        repository.CommitAll("Base one");

        var divergence = await _reader.CountDivergenceAsync(repository.Path, "main", "lf/lane", CancellationToken.None);

        divergence.Should().Be((1, 2));
    }

    [Fact]
    public async Task ReadFileAtCommitAsync_Should_ReturnContentOrNull_When_FileExistsOrNot()
    {
        using var repository = GitTestRepository.Create();

        var existing = await _reader.ReadFileAtCommitAsync(repository.Path, "main", "src/App.cs", CancellationToken.None);
        var missing = await _reader.ReadFileAtCommitAsync(repository.Path, "main", "src/Missing.cs", CancellationToken.None);

        existing.Should().Be("class App {}\n");
        missing.Should().BeNull();
    }

    [Fact]
    public async Task ReadFileAtCommitAsync_Should_PropagateGitFailure_When_CommitIsInvalid()
    {
        using var repository = GitTestRepository.Create();

        var read = () => _reader.ReadFileAtCommitAsync(
            repository.Path,
            "not-a-commit",
            "src/App.cs",
            CancellationToken.None);

        await read.Should().ThrowAsync<GitCommandException>();
    }

    [Fact]
    public async Task GetCommitParentsAsync_Should_ReturnParentsRootAndNull_When_CommitsVary()
    {
        using var repository = GitTestRepository.Create();
        var root = repository.Git(null, "rev-parse", "HEAD").Trim();
        repository.WriteFile("second.txt", "second\n");
        repository.CommitAll("Second commit");
        var second = repository.Git(null, "rev-parse", "HEAD").Trim();

        (await _reader.GetCommitParentsAsync(repository.Path, second, CancellationToken.None)).Should().Equal(root);
        (await _reader.GetCommitParentsAsync(repository.Path, root, CancellationToken.None)).Should().BeEmpty();
        (await _reader.GetCommitParentsAsync(repository.Path, new string('0', 40), CancellationToken.None)).Should().BeNull();
    }

    [Fact]
    public async Task GetCommitParentsAsync_Should_PropagateGitFailure_When_RepositoryIsInvalid()
    {
        var path = Path.Combine(Path.GetTempPath(), "laneforge-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(path);
        var read = () => _reader.GetCommitParentsAsync(path, new string('0', 40), CancellationToken.None);

        try
        {
            await read.Should().ThrowAsync<GitCommandException>();
        }
        finally
        {
            Directory.Delete(path);
        }
    }
}
