using Laneforge.Git.GitHub;

namespace Laneforge.Git.IntegrationTests.GitHub;

public sealed class GitHubProcessTests : GitHubTestBase
{
    [Fact]
    public async Task Arguments_are_passed_unchanged()
    {
        var process = Harness.Services.GetRequiredService<GitHubProcess>();

        using var output = await process.RunAsync(GhCommand.PrView, FakeAgentExecutables.GitHubCli, Repository.Path, ["pr", "view", "branch with space", "--json", "a,b"], ReadOnlyMemory<byte>.Empty, Token);

        State.Calls.Should().Equal("pr view branch with space --json a,b");
    }

    [Fact]
    public async Task Missing_executable_is_cli_missing()
    {
        var process = Harness.Services.GetRequiredService<GitHubProcess>();

        var act = () => process.RunAsync(GhCommand.Version, Path.Combine(Repository.RootPath, "no-gh"), Repository.Path, ["--version"], ReadOnlyMemory<byte>.Empty, Token);

        (await act.Should().ThrowAsync<GitHubUnavailableException>()).Which.Access.Availability.Should().Be(GitHubAvailability.CliMissing);
    }
}
