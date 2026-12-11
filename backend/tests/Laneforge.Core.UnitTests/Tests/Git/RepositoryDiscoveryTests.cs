using Laneforge.Core.Git.Exceptions;

namespace Laneforge.Core.UnitTests.Tests.Git;

public sealed class RepositoryDiscoveryTests : IDisposable
{
    private readonly GitTestRepository _anchor = GitTestRepository.Create();
    private readonly RepositoryDiscovery _discovery =
        new(TestPlatform.GitReader(), new RepositoryLocator(TestPlatform.GitReader()), TestPlatform.PathRules);

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private string ScanRoot => Path.Combine(_anchor.RootPath, "scan");

    public void Dispose() => _anchor.Dispose();

    [Fact]
    public async Task DiscoverAsync_Should_FindRepositoriesUpToDepthThree()
    {
        CreateRepository("a");
        CreateRepository(Path.Combine("group", "b"));
        CreateRepository(Path.Combine("x", "y", "c"));
        CreateRepository(Path.Combine("x", "y", "z", "d"));

        var found = await _discovery.DiscoverAsync(ScanRoot, Token);

        found.Select(repository => repository.RelativePath)
            .Should().Equal("a", Path.Combine("group", "b"), Path.Combine("x", "y", "c"));
    }

    [Fact]
    public async Task DiscoverAsync_Should_SkipNodeModulesHiddenFoldersAndNestedRepositories()
    {
        CreateRepository("a");
        CreateRepository(Path.Combine("a", "vendor", "inner"));
        CreateRepository(Path.Combine("node_modules", "package"));
        CreateRepository(Path.Combine("tools", "node_modules", "package"));
        CreateRepository(Path.Combine(".hidden", "secret"));

        var found = await _discovery.DiscoverAsync(ScanRoot, Token);

        found.Select(repository => repository.RelativePath).Should().Equal("a");
    }

    [Fact]
    public async Task DiscoverAsync_Should_SkipLinkedWorktrees()
    {
        var main = CreateRepository("app");
        _anchor.Git(main, "worktree", "add", "--quiet", "-b", "lf/lane", Path.Combine(ScanRoot, "app-lane"));

        var found = await _discovery.DiscoverAsync(ScanRoot, Token);

        found.Select(repository => repository.RelativePath).Should().Equal("app");
    }

    [Fact]
    public async Task DiscoverAsync_Should_ReturnRootItself_When_RootIsRepository()
    {
        Directory.CreateDirectory(ScanRoot);
        InitializeRepository(ScanRoot, "main", commit: true);

        var found = await _discovery.DiscoverAsync(ScanRoot, Token);

        found.Should().ContainSingle().Which.RelativePath.Should().Be(".");
    }

    [Fact]
    public async Task DiscoverAsync_Should_ReportBranchLastCommitAndBaseBranch()
    {
        var path = CreateRepository("app", "trunk");

        var found = (await _discovery.DiscoverAsync(ScanRoot, Token)).Should().ContainSingle().Which;

        found.Path.Should().Be(TopLevel(path));
        found.Branch.Should().Be("trunk");
        found.BaseBranch.Should().Be("trunk");
        found.LastCommitAt.Should().BeCloseTo(DateTimeOffset.UtcNow, TimeSpan.FromMinutes(5));
    }

    [Fact]
    public async Task DiscoverAsync_Should_ReportNoBranch_When_HeadIsDetached()
    {
        var path = CreateRepository("app");
        _anchor.Git(path, "checkout", "--quiet", "--detach");

        var found = (await _discovery.DiscoverAsync(ScanRoot, Token)).Should().ContainSingle().Which;

        found.Branch.Should().BeNull();
        found.BaseBranch.Should().Be("main");
    }

    [Fact]
    public async Task DiscoverAsync_Should_ReportNoCommitAndNoBaseBranch_When_RepositoryIsEmpty()
    {
        CreateRepository("empty", "main", commit: false);

        var found = (await _discovery.DiscoverAsync(ScanRoot, Token)).Should().ContainSingle().Which;

        found.Branch.Should().Be("main");
        found.LastCommitAt.Should().BeNull();
        found.BaseBranch.Should().BeNull();
    }

    [Fact]
    public async Task DiscoverAsync_Should_ThrowFolderNotFound_When_FolderIsMissing()
    {
        var discover = () => _discovery.DiscoverAsync(ScanRoot, Token);

        await discover.Should().ThrowAsync<RepositoryFolderNotFoundException>();
    }

    [Fact]
    public async Task DiscoverAsync_Should_StopWithCancellation_When_TokenIsCancelled()
    {
        CreateRepository("a");
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();

        var discover = () => _discovery.DiscoverAsync(ScanRoot, cancellation.Token);

        await discover.Should().ThrowAsync<OperationCanceledException>();
    }

    private string CreateRepository(string relativePath, string branch = "main", bool commit = true)
    {
        var path = Path.Combine(ScanRoot, relativePath);
        Directory.CreateDirectory(path);
        InitializeRepository(path, branch, commit);
        return path;
    }

    private void InitializeRepository(string path, string branch, bool commit)
    {
        _anchor.Git(path, "init", "--quiet", "--initial-branch", branch);
        if (!commit)
        {
            return;
        }

        File.WriteAllText(Path.Combine(path, "README.md"), "# Test\n");
        _anchor.Git(path, "add", "--all");
        _anchor.Git(path, "commit", "--quiet", "--message", "Initial commit");
    }

    private string TopLevel(string path) => TestPlatform.PathRules.Normalize(_anchor.Git(path, "rev-parse", "--show-toplevel").Trim());
}
