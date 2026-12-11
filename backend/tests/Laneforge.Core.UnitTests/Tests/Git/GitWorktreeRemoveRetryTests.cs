using Laneforge.Core.Common.FileSystem;

namespace Laneforge.Core.UnitTests.Tests.Git;

public sealed class GitWorktreeRemoveRetryTests
{
    private const string LockedError = "error: failed to delete 'C:/lanes/fix': Permission denied";

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task RemoveAsync_Should_Retry_When_RemovalFailsTransiently()
    {
        var git = new FailingGitRunner(failures: 2, LockedError);
        var manager = new GitWorktreeManager(git, new RetryProfile(3), new WindowsPathRules());

        await manager.RemoveAsync(@"C:\repo", @"C:\lanes\fix", force: false, Token);

        git.Calls.Should().Be(3);
    }

    [Fact]
    public async Task RemoveAsync_Should_ThrowAfterLastAttempt_When_RemovalKeepsFailing()
    {
        var git = new FailingGitRunner(failures: 10, LockedError);
        var manager = new GitWorktreeManager(git, new RetryProfile(3), new WindowsPathRules());

        var act = () => manager.RemoveAsync(@"C:\repo", @"C:\lanes\fix", force: true, Token);

        await act.Should().ThrowAsync<GitCommandException>();
        git.Calls.Should().Be(4);
    }

    [Fact]
    public async Task RemoveAsync_Should_NotRetry_When_WorktreeHasLocalChanges()
    {
        var git = new FailingGitRunner(
            failures: 10,
            "fatal: 'C:/lanes/fix' contains modified or untracked files, use --force to delete it");
        var manager = new GitWorktreeManager(git, new RetryProfile(3), new WindowsPathRules());

        var act = () => manager.RemoveAsync(@"C:\repo", @"C:\lanes\fix", force: false, Token);

        await act.Should().ThrowAsync<GitCommandException>();
        git.Calls.Should().Be(1);
    }

    [Fact]
    public async Task RemoveAsync_Should_RunOnce_When_ProfileHasNoRetries()
    {
        var git = new FailingGitRunner(failures: 1, LockedError);
        var manager = new GitWorktreeManager(git, new RetryProfile(0), new UnixPathRules());

        var act = () => manager.RemoveAsync("/repo", "/lanes/fix", force: false, Token);

        await act.Should().ThrowAsync<GitCommandException>();
        git.Calls.Should().Be(1);
    }

    private sealed class RetryProfile(int retries) : IGitPlatformProfile
    {
        public IReadOnlyList<string> GlobalArguments => [];

        public IReadOnlyList<TimeSpan> WorktreeRemoveRetryDelays => [.. Enumerable.Repeat(TimeSpan.Zero, retries)];
    }

    private sealed class FailingGitRunner(int failures, string standardError) : IGitCommandRunner
    {
        public int Calls { get; private set; }

        public Task<string> RunAsync(string workingDirectory, IReadOnlyList<string> arguments, CancellationToken cancellationToken) =>
            RunAsync(workingDirectory, arguments, [0], cancellationToken);

        public Task<string> RunAsync(
            string workingDirectory,
            IReadOnlyList<string> arguments,
            IReadOnlyCollection<int> acceptedExitCodes,
            CancellationToken cancellationToken)
        {
            Calls++;
            return Calls <= failures
                ? throw new GitCommandException(string.Join(' ', arguments), 1, standardError)
                : Task.FromResult(string.Empty);
        }

        public Task<GitCommandResult> ExecuteAsync(
            string workingDirectory,
            IReadOnlyList<string> arguments,
            IReadOnlyDictionary<string, string>? environment,
            CancellationToken cancellationToken) =>
            throw new NotSupportedException();
    }
}
