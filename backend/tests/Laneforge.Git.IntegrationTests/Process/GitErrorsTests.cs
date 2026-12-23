using Laneforge.Git.Process;

namespace Laneforge.Git.IntegrationTests.Process;

public sealed class GitErrorsTests : GitTestBase
{
    private async Task<GitErrorKind> KindOfAsync(GitCommand command, string workingDirectory, params string[] arguments)
    {
        using var output = await Harness.Services.GetRequiredService<GitProcess>()
            .RunAsync(GitInvocation.Of(command, workingDirectory, arguments), Token);
        output.ExitCode.Should().NotBe(0);
        return GitErrors.KindOf(command, output.StandardError);
    }

    [Fact]
    public async Task Kinds_from_real_stderr()
    {
        Repository.CreateBranch("existing");

        (await KindOfAsync(GitCommand.RevParse, Repository.Path, "rev-parse", "--verify", "missing^{commit}")).Should().Be(GitErrorKind.RevisionNotFound);
        (await KindOfAsync(GitCommand.UpdateRef, Repository.Path, "update-ref", "refs/heads/existing", Repository.Head(), "")).Should().NotBe(GitErrorKind.LockContention);
        (await KindOfAsync(GitCommand.WorktreeAdd, Repository.Path, "worktree", "add", "-b", "existing", Path.Combine(Repository.RootPath, "w"), "HEAD")).Should().Be(GitErrorKind.BranchExists);
    }

    [Fact]
    public async Task Not_a_repository()
    {
        var folder = Path.Combine(Repository.RootPath, "plain");
        Directory.CreateDirectory(folder);

        (await KindOfAsync(GitCommand.Status, folder, "status")).Should().Be(GitErrorKind.NotARepository);
    }

    [Fact]
    public void Transient_worktree_removal_rule()
    {
        GitErrors.IsTransientWorktreeRemoval("error: failed to delete 'x': Permission denied").Should().BeTrue();
        GitErrors.IsTransientWorktreeRemoval("fatal: 'x' is not a working tree").Should().BeFalse();
    }
}
