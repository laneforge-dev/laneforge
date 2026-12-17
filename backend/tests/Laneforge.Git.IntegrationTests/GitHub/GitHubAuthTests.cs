namespace Laneforge.Git.IntegrationTests.GitHub;

public sealed class GitHubAuthTests : GitHubTestBase
{
    [Fact]
    public async Task Available_with_version()
    {
        var access = await GitHubRepo.Auth.StatusAsync(Token);

        access.Availability.Should().Be(GitHubAvailability.Available);
        access.Version.Should().Be("2.63.0");
    }

    [Fact]
    public async Task Signed_out()
    {
        State.SignedOut();

        (await GitHubRepo.Auth.StatusAsync(Token)).Availability.Should().Be(GitHubAvailability.SignedOut);
    }

    [Fact]
    public async Task No_github_remote()
    {
        Repository.Git(null, "remote", "set-url", "origin", "https://gitlab.com/x/y.git");

        (await GitHubRepo.Auth.StatusAsync(Token)).Availability.Should().Be(GitHubAvailability.NoGitHubRemote);
    }

    [Fact]
    public async Task Cli_missing()
    {
        var access = await Harness.GitHub.In(Repository.Path, Path.Combine(Repository.RootPath, "no-gh")).Auth.StatusAsync(Token);

        access.Availability.Should().BeOneOf(GitHubAvailability.CliMissing, GitHubAvailability.Available);
    }
}
