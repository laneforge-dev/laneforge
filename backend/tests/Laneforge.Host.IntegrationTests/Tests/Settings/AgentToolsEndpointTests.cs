using Laneforge.Contracts.Features.Settings.Endpoints.GetAgentTools;
using Laneforge.Contracts.Features.Settings.Endpoints.UpdateSettings;
using Laneforge.Contracts.Features.Settings.Models;

namespace Laneforge.Host.IntegrationTests.Tests.Settings;

public sealed class AgentToolsEndpointTests
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task GetAgentTools_Should_ReturnPathsAndCodexLogin_When_ToolsAreFound()
    {
        await using var server = await HostTestServer.StartAsync(
            new Dictionary<string, string?>
            {
                ["ClaudeCodeOptions:ExecutablePath"] = FakeAgentExecutables.Claude,
                ["CodexOptions:ExecutablePath"] = FakeAgentExecutables.Codex,
                ["GitHubCliOptions:ExecutablePath"] = FakeAgentExecutables.GitHubCli
            },
            Token);

        var tools = await GetAsync(server);

        tools.Should().Be(new GetAgentToolsResponse(
            FakeAgentExecutables.Claude,
            FakeAgentExecutables.Codex,
            CodexLoginStatusContract.NotLoggedIn,
            "2.0.45",
            "0.177.1",
            FakeAgentExecutables.GitHubCli,
            "2.63.0",
            true));
    }

    [Fact]
    public async Task GetAgentTools_Should_ReturnLoggedIn_When_CodexHasAccount()
    {
        await using var server = await HostTestServer.StartAsync(
            new Dictionary<string, string?> { ["CodexOptions:ExecutablePath"] = FakeAgentExecutables.CodexLoggedIn },
            Token);

        var tools = await GetAsync(server);

        tools!.CodexPath.Should().Be(FakeAgentExecutables.CodexLoggedIn);
        tools.CodexLogin.Should().Be(CodexLoginStatusContract.LoggedIn);
    }

    [Fact]
    public async Task GetAgentTools_Should_ReturnNullPathsAndUnknownLogin_When_ToolsAreMissing()
    {
        await using var server = await HostTestServer.StartAsync(
            new Dictionary<string, string?>
            {
                ["ClaudeCodeOptions:ExecutablePath"] = "/nonexistent/claude",
                ["CodexOptions:ExecutablePath"] = "/nonexistent/codex",
                ["GitHubCliOptions:ExecutablePath"] = "/nonexistent/gh"
            },
            Token);

        var tools = await GetAsync(server);

        tools.Should().Be(new GetAgentToolsResponse(null, null, CodexLoginStatusContract.Unknown));
    }

    [Fact]
    public async Task GetAgentTools_Should_UseStoredPath_When_SettingsAreSet()
    {
        await using var server = await HostTestServer.StartAsync(
            new Dictionary<string, string?> { ["CodexOptions:ExecutablePath"] = "/nonexistent/codex" },
            Token);
        using (await server.Client.PutAsJsonAsync(
                   ApiRoutes.Settings.Root,
                   new UpdateSettingsRequest("acceptEdits", null, FakeAgentExecutables.Codex),
                   LaneforgeJsonContext.Default.UpdateSettingsRequest,
                   Token))
        {
        }

        var tools = await GetAsync(server);

        tools!.CodexPath.Should().Be(FakeAgentExecutables.Codex);
        tools.CodexLogin.Should().Be(CodexLoginStatusContract.NotLoggedIn);
    }

    [Fact]
    public async Task GetAgentTools_Should_ReturnNewPath_When_SettingsChangeAfterCachedCheck()
    {
        await using var server = await HostTestServer.StartAsync(
            new Dictionary<string, string?> { ["CodexOptions:ExecutablePath"] = "/nonexistent/codex" },
            Token);
        (await GetAsync(server))!.CodexPath.Should().BeNull();
        (await GetAsync(server))!.CodexPath.Should().BeNull();

        using (await server.Client.PutAsJsonAsync(
                   ApiRoutes.Settings.Root,
                   new UpdateSettingsRequest("acceptEdits", null, FakeAgentExecutables.Codex),
                   LaneforgeJsonContext.Default.UpdateSettingsRequest,
                   Token))
        {
        }

        (await GetAsync(server))!.CodexPath.Should().Be(FakeAgentExecutables.Codex);
    }

    [Fact]
    public async Task GetAgentTools_Should_ProbeGitHubCli_When_PathIsCmdShim()
    {
        Assert.SkipUnless(OperatingSystem.IsWindows(), "Command shims exist on Windows only.");
        var directory = Directory.CreateTempSubdirectory("laneforge gh shim-").FullName;
        try
        {
            var shim = Path.Combine(directory, "gh.cmd");
            await File.WriteAllTextAsync(shim, $"@\"{FakeAgentExecutables.GitHubCli}\" %*\r\n", Token);
            await using var server = await HostTestServer.StartAsync(
                new Dictionary<string, string?> { ["GitHubCliOptions:ExecutablePath"] = shim },
                Token);

            var tools = await GetAsync(server);

            tools!.GitHubCliPath.Should().Be(shim);
            tools.GitHubCliVersion.Should().Be("2.63.0");
            tools.GitHubAuthenticated.Should().BeTrue();
        }
        finally
        {
            TestDirectory.Delete(directory);
        }
    }

    private static Task<GetAgentToolsResponse?> GetAsync(HostTestServer server) =>
        server.Client.GetFromJsonAsync(ApiRoutes.Settings.Tools, LaneforgeJsonContext.Default.GetAgentToolsResponse, Token);
}
