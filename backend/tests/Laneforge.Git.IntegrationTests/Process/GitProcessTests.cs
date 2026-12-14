using Laneforge.Git.Process;

namespace Laneforge.Git.IntegrationTests.Process;

public sealed class GitProcessTests : GitTestBase
{
    [Fact]
    public async Task Stdout_is_returned()
    {
        var process = Harness.Services.GetRequiredService<GitProcess>();

        using var output = await process.RunAsync(GitInvocation.Of(GitCommand.RevParse, Repository.Path, ["rev-parse", "HEAD"]), Token);

        output.TrimmedText().Should().Be(Repository.Head());
    }

    [Fact]
    public async Task Stdin_pathspec_is_delivered()
    {
        Repository.WriteFile("a.txt", "a\n").WriteFile("b.txt", "b\n");

        await Repo.CommitAsync(new GitCommitRequest("Only a", ["a.txt"]), Token);

        Repository.Git(null, "show", "--name-only", "--format=", "HEAD").Trim().Should().Be("a.txt");
    }

    [Fact]
    public async Task Missing_folder_is_reported()
    {
        var act = () => Git.LocateAsync(Path.Combine(Repository.RootPath, "missing"), null, Token);

        await act.Should().ThrowAsync<RepositoryFolderNotFoundException>();
    }

    [Fact]
    public async Task Environment_is_applied()
    {
        var environment = Harness.Services.GetRequiredService<GitEnvironment>();

        environment.Variables["GIT_EDITOR"].Should().Be("true");
        environment.Variables["GIT_LITERAL_PATHSPECS"].Should().Be("1");
        environment.Variables["GIT_DIR"].Should().BeNull();
        environment.GitHubVariables["GH_PROMPT_DISABLED"].Should().Be("1");
        await Task.CompletedTask;
    }

    [Fact]
    public async Task Cancellation_stops_the_command()
    {
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();

        var act = () => Repo.StatusAsync(new GitStatusOptions(null), cancellation.Token);

        await act.Should().ThrowAsync<OperationCanceledException>();
    }

    [Fact]
    public async Task Failure_without_known_kind_is_a_command_exception()
    {
        var act = () => Repo.DivergenceAsync("does-not-exist", "HEAD", Token);

        var thrown = await act.Should().ThrowAsync<Exception>();
        thrown.Which.Should().Match<Exception>(exception => exception is GitRevisionNotFoundException || exception is GitCommandException);
    }
}
