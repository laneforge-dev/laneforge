namespace Laneforge.Git.IntegrationTests.GitHub;

public sealed class GitHubReadinessTests : GitHubTestBase
{
    [Fact]
    public async Task Available_signed_in_with_account()
    {
        _ = GitHubRepo;

        var installation = await Harness.GitHub.InspectAsync(Token);

        installation.Should().Be(new GitHubInstallation(true, "2.63.0", true, "octo-test"));
    }

    [Fact]
    public async Task Signed_out()
    {
        State.SignedOut();
        _ = GitHubRepo;

        (await Harness.GitHub.InspectAsync(Token)).SignedIn.Should().BeFalse();
    }

    [Fact]
    public async Task A_status_check_without_an_answer_is_not_signed_out()
    {
        State.HangingAuthStatus();
        _ = GitHubRepo;

        var installation = await Harness.GitHub.InspectAsync(Token);

        installation.SignedIn.Should().BeTrue();
        installation.Account.Should().BeNull();
    }

    [Fact]
    public async Task Second_call_is_served_from_cache()
    {
        _ = GitHubRepo;
        await Harness.GitHub.InspectAsync(Token);
        Harness.Processes.Reset();

        await Harness.GitHub.InspectAsync(Token);

        Harness.Processes.Count.Should().Be(0);
    }

    [Fact]
    public async Task Changed_executable_path_probes_again()
    {
        _ = GitHubRepo;
        await Harness.GitHub.InspectAsync(Token);
        _ = Harness.GitHub.In(Repository.Path, Path.Combine(Repository.RootPath, "no-gh"));
        await Harness.GitHub.InspectAsync(Token);
        _ = Harness.GitHub.In(Repository.Path, FakeAgentExecutables.GitHubCli);
        Harness.Processes.Reset();

        await Harness.GitHub.InspectAsync(Token);

        Harness.Processes.Count.Should().Be(2);
    }
}
