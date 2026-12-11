using Laneforge.Core.Git.Exceptions;

namespace Laneforge.Core.UnitTests.Tests.Git;

public sealed class RepositoryLocatorTests
{
    private readonly RepositoryLocator _locator = new(TestPlatform.GitReader());

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task LocateAsync_Should_ReturnMainWorktreeAndMain_When_PathIsInsideRepository()
    {
        using var repository = GitTestRepository.Create();

        var located = await _locator.LocateAsync(Path.Combine(repository.Path, "src"), null, Token);

        Path.GetFullPath(located.MainWorktreePath).Should().Be(Path.GetFullPath(repository.Path));
        located.BaseBranch.Should().Be("main");
    }

    [Fact]
    public async Task LocateAsync_Should_ReturnMainWorktree_When_PathIsLinkedWorktree()
    {
        using var repository = GitTestRepository.Create();
        var worktree = repository.AddWorktree("feature", "feature");

        var located = await _locator.LocateAsync(worktree, null, Token);

        Path.GetFullPath(located.MainWorktreePath).Should().Be(Path.GetFullPath(repository.Path));
    }

    [Fact]
    public async Task LocateAsync_Should_UseMaster_When_MainIsMissing()
    {
        using var repository = GitTestRepository.Create("master");

        var located = await _locator.LocateAsync(repository.Path, null, Token);

        located.BaseBranch.Should().Be("master");
    }

    [Fact]
    public async Task LocateAsync_Should_UseRequestedBranch_When_ItExists()
    {
        using var repository = GitTestRepository.Create("trunk");

        var located = await _locator.LocateAsync(repository.Path, "trunk", Token);

        located.BaseBranch.Should().Be("trunk");
    }

    [Fact]
    public async Task LocateAsync_Should_ThrowFolderNotFound_When_FolderIsMissing()
    {
        var path = Path.Combine(Path.GetTempPath(), "laneforge-tests", Guid.NewGuid().ToString("N"));

        var locate = () => _locator.LocateAsync(path, null, Token);

        (await locate.Should().ThrowAsync<RepositoryFolderNotFoundException>())
            .WithMessage($"The folder '{path}' does not exist.");
    }

    [Fact]
    public async Task LocateAsync_Should_ThrowNotAGitRepository_When_FolderIsNotGit()
    {
        var path = Path.Combine(Path.GetTempPath(), "laneforge-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(path);
        try
        {
            var locate = () => _locator.LocateAsync(path, null, Token);

            (await locate.Should().ThrowAsync<NotAGitRepositoryException>())
                .WithMessage($"The folder '{path}' is not inside a git repository.");
        }
        finally
        {
            Directory.Delete(path, recursive: true);
        }
    }

    [Fact]
    public async Task LocateAsync_Should_ThrowBareRepository_When_MainWorktreeIsBare()
    {
        using var repository = GitTestRepository.Create();
        var barePath = Path.Combine(repository.RootPath, "bare.git");
        var worktreePath = Path.Combine(repository.RootPath, "bare-worktree");
        repository.Git(null, "clone", "--quiet", "--bare", repository.Path, barePath);
        repository.Git(barePath, "worktree", "add", "--quiet", worktreePath, "main");

        var locate = () => _locator.LocateAsync(worktreePath, null, Token);

        await locate.Should().ThrowAsync<BareRepositoryException>();
    }

    [Fact]
    public async Task LocateAsync_Should_UseRemoteDefaultBranch_When_MainAndMasterAreMissing()
    {
        using var repository = GitTestRepository.Create("trunk");
        repository.AddOrigin();
        repository.Git(null, "symbolic-ref", "refs/remotes/origin/HEAD", "refs/remotes/origin/trunk");
        repository.Git(null, "checkout", "--quiet", "-b", "feature");

        var located = await _locator.LocateAsync(repository.Path, null, Token);

        located.BaseBranch.Should().Be("trunk");
    }

    [Fact]
    public async Task LocateAsync_Should_UseCurrentBranch_When_NoDefaultOrRemoteBranchExists()
    {
        using var repository = GitTestRepository.Create("trunk");

        var located = await _locator.LocateAsync(repository.Path, null, Token);

        located.BaseBranch.Should().Be("trunk");
    }

    [Fact]
    public async Task LocateAsync_Should_ThrowBaseBranchNotFoundWithoutRequest_When_NoBranchHasCommits()
    {
        using var repository = GitTestRepository.Create("trunk");
        repository.Git(null, "checkout", "--quiet", "--orphan", "empty");

        var locate = () => _locator.LocateAsync(repository.Path, " ", Token);

        (await locate.Should().ThrowAsync<BaseBranchNotFoundException>())
            .Which.RequestedBranch.Should().BeNull();
    }

    [Fact]
    public async Task LocateAsync_Should_ThrowBaseBranchNotFoundWithRequest_When_RequestedBranchIsMissing()
    {
        using var repository = GitTestRepository.Create();

        var locate = () => _locator.LocateAsync(repository.Path, "nope", Token);

        (await locate.Should().ThrowAsync<BaseBranchNotFoundException>())
            .WithMessage("The base branch 'nope' does not exist.");
    }
}
