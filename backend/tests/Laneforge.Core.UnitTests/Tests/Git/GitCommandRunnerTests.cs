namespace Laneforge.Core.UnitTests.Tests.Git;

public sealed class GitCommandRunnerTests
{
    private readonly GitCommandRunner _runner = TestPlatform.GitRunner();

    [Fact]
    public async Task RunAsync_Should_ReturnStandardOutput_When_CommandSucceeds()
    {
        using var repository = GitTestRepository.Create();

        var output = await _runner.RunAsync(repository.Path, ["rev-parse", "--abbrev-ref", "HEAD"], CancellationToken.None);

        output.Trim().Should().Be("main");
    }

    [Fact]
    public async Task RunAsync_Should_GiveGitAnEmptyClosedStandardInput()
    {
        using var repository = GitTestRepository.Create();
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(10));

        var output = await _runner.RunAsync(repository.Path, ["hash-object", "--stdin"], timeout.Token);

        output.Trim().Should().Be("e69de29bb2d1d6434b8b29ae775ad8c2e48c5391");
    }

    [Fact]
    public async Task RunAsync_Should_ThrowDirectoryNotFound_When_FolderDoesNotExist()
    {
        var missing = Path.Combine(Path.GetTempPath(), "laneforge-tests", Guid.NewGuid().ToString("N"));

        var act = () => _runner.RunAsync(missing, ["status"], CancellationToken.None);

        await act.Should().ThrowAsync<DirectoryNotFoundException>();
    }

    [Fact]
    public async Task RunAsync_Should_ThrowWithExitCodeAndStandardError_When_CommandFails()
    {
        using var repository = GitTestRepository.Create();

        var act = () => _runner.RunAsync(repository.Path, ["rev-parse", "--verify", "missing-ref"], CancellationToken.None);

        var exception = (await act.Should().ThrowAsync<GitCommandException>()).Which;
        exception.ExitCode.Should().NotBe(0);
        exception.StandardError.Should().NotBeNullOrWhiteSpace();
        exception.Message.Should().Contain("git rev-parse --verify missing-ref");
    }

    [Fact]
    public async Task RunAsync_Should_EnableLongPathsWithoutWritingConfig_When_RunningOnWindows()
    {
        using var repository = GitTestRepository.Create();

        var output = await _runner.RunAsync(repository.Path, ["config", "--get", "core.longpaths"], [0, 1], CancellationToken.None);

        output.Trim().Should().Be(OperatingSystem.IsWindows() ? "true" : string.Empty);
        File.ReadAllText(Path.Combine(repository.Path, ".git", "config")).Should().NotContain("longpaths");
    }

    [Fact]
    public async Task RunAsync_Should_ThrowOperationCanceled_When_TokenIsCanceled()
    {
        using var repository = GitTestRepository.Create();
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();

        var act = () => _runner.RunAsync(repository.Path, ["status"], cancellation.Token);

        await act.Should().ThrowAsync<OperationCanceledException>();
    }
}
