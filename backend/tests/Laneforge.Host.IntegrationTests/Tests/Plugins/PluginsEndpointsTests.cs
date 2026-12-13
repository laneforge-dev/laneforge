using System.Text.Json;
using Laneforge.Contracts.Features.Events.Models;
using Laneforge.Contracts.Features.Plugins.Endpoints.GetPlugins;
using Laneforge.Contracts.Features.Plugins.Endpoints.InstallPlugin;
using Laneforge.Contracts.Features.Plugins.Endpoints.RemovePlugin;
using Laneforge.Contracts.Features.Plugins.Models;
using Laneforge.Host.Features.Events.Services;

namespace Laneforge.Host.IntegrationTests.Tests.Plugins;

public sealed class PluginsEndpointsTests : IDisposable
{
    private readonly string _plugins = PluginFiles();

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    public void Dispose() => Directory.Delete(_plugins, recursive: true);

    [Fact]
    public async Task RecheckPlugins_Should_ReportInstalled_When_UserScopePluginAndTrustedHooksExist()
    {
        await using var server = await HostTestServer.StartAsync(Settings(FakeAgentExecutables.Claude, FakeAgentExecutables.CodexWithTrustedHooks), Token);

        var response = await RecheckAsync(server);

        Statuses(response).Should().Equal(
            (AgentVendorContract.ClaudeCode, PluginStatusContract.Installed),
            (AgentVendorContract.Codex, PluginStatusContract.Installed));
    }

    [Fact]
    public async Task RecheckPlugins_Should_ReportNotInstalled_When_PluginsAreMissing()
    {
        await using var server = await HostTestServer.StartAsync(Settings(FakeAgentExecutables.ClaudeWithoutPlugin, FakeAgentExecutables.CodexWithoutPlugin), Token);

        var response = await RecheckAsync(server);

        Statuses(response).Should().Equal(
            (AgentVendorContract.ClaudeCode, PluginStatusContract.NotInstalled),
            (AgentVendorContract.Codex, PluginStatusContract.NotInstalled));
    }

    [Fact]
    public async Task RecheckPlugins_Should_ReportHooksUntrusted_When_CodexHooksAreNotTrusted()
    {
        await using var server = await HostTestServer.StartAsync(Settings(FakeAgentExecutables.Claude, FakeAgentExecutables.Codex), Token);

        var response = await RecheckAsync(server);

        Status(response, AgentVendorContract.Codex).Should().Be(PluginStatusContract.HooksUntrusted);
    }

    [Fact]
    public async Task RecheckPlugins_Should_ReportCliMissing_When_ExecutablesDoNotExist()
    {
        var missing = Path.Combine(Path.GetTempPath(), $"laneforge-missing-{Guid.NewGuid():N}", "nothing");
        await using var server = await HostTestServer.StartAsync(Settings(missing, missing), Token);

        var response = await RecheckAsync(server);

        Statuses(response).Should().Equal(
            (AgentVendorContract.ClaudeCode, PluginStatusContract.CliMissing),
            (AgentVendorContract.Codex, PluginStatusContract.CliMissing));
    }

    [Fact]
    public async Task RecheckPlugins_Should_ReportCheckFailed_When_CliOutputIsNotAPluginList()
    {
        await using var server = await HostTestServer.StartAsync(Settings(FakeAgentExecutables.Arguments, FakeAgentExecutables.Arguments), Token);

        var response = await RecheckAsync(server);

        Statuses(response).Should().Equal(
            (AgentVendorContract.ClaudeCode, PluginStatusContract.CheckFailed),
            (AgentVendorContract.Codex, PluginStatusContract.CheckFailed));
    }

    [Fact]
    public async Task GetPlugins_Should_ReturnStartupCheckResult_When_HostStarts()
    {
        var settings = Settings(FakeAgentExecutables.ClaudeWithoutPlugin, FakeAgentExecutables.CodexWithTrustedHooks);
        settings["PluginStatusOptions:CheckOnStart"] = "true";
        await using var server = await HostTestServer.StartAsync(settings, Token);

        var response = await WaitForAsync(server, plugins => plugins.Plugins.All(plugin => plugin.Status != PluginStatusContract.Checking));

        Statuses(response).Should().Equal(
            (AgentVendorContract.ClaudeCode, PluginStatusContract.NotInstalled),
            (AgentVendorContract.Codex, PluginStatusContract.Installed));
    }

    [Fact]
    public async Task RecheckPlugins_Should_PublishCheckingThenResult_When_Requested()
    {
        await using var server = await HostTestServer.StartAsync(Settings(FakeAgentExecutables.Claude, FakeAgentExecutables.CodexWithTrustedHooks), Token);
        using var subscription = server.GetRequiredService<ServerEventBroadcaster>().Subscribe();

        await RecheckAsync(server);

        List<GetPluginsResponse> published = [];
        while (subscription.TryRead(out var item))
        {
            if (item.EventType == ServerEventTypes.PluginsUpdated)
            {
                published.Add(JsonSerializer.Deserialize(item.Data, LaneforgeJsonContext.Default.GetPluginsResponse)!);
            }
        }

        published.Select(response => response.Plugins.Select(plugin => plugin.Status).Distinct().Single()).Should().Equal(
            PluginStatusContract.Checking,
            PluginStatusContract.Installed);
    }

    [Fact]
    public async Task InstallPlugin_Should_InstallAndRecheck_When_ClaudePluginFilesExist()
    {
        var settings = Settings(FakeAgentExecutables.Claude, FakeAgentExecutables.CodexWithTrustedHooks);
        settings["PluginStatusOptions:PluginDirectory"] = _plugins;
        await using var server = await HostTestServer.StartAsync(settings, Token);

        using var response = await InstallAsync(server, AgentVendorContract.ClaudeCode);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = (await response.Content.ReadFromJsonAsync(LaneforgeJsonContext.Default.GetPluginsResponse, Token))!;
        Status(body, AgentVendorContract.ClaudeCode).Should().Be(PluginStatusContract.Installed);
    }

    [Fact]
    public async Task InstallPlugin_Should_InstallAndTrustHooks_When_CodexPluginFilesExist()
    {
        var settings = Settings(FakeAgentExecutables.Claude, FakeAgentExecutables.Codex);
        settings["PluginStatusOptions:PluginDirectory"] = _plugins;
        await using var server = await HostTestServer.StartAsync(settings, Token);

        using var response = await InstallAsync(server, AgentVendorContract.Codex);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task InstallPlugin_Should_Fail_When_PluginFilesAreMissing()
    {
        var settings = Settings(FakeAgentExecutables.Claude, FakeAgentExecutables.Codex);
        settings["PluginStatusOptions:PluginDirectory"] = Path.Combine(Path.GetTempPath(), $"laneforge-missing-{Guid.NewGuid():N}");
        await using var server = await HostTestServer.StartAsync(settings, Token);

        using var response = await InstallAsync(server, AgentVendorContract.ClaudeCode);

        response.StatusCode.Should().Be(HttpStatusCode.BadGateway);
        (await ProblemResponse.ReadAsync(response, Token)).ErrorCode.Should().Be(ErrorCodes.PluginInstallFailed);
    }

    [Fact]
    public async Task InstallPlugin_Should_Fail_When_CliIsMissing()
    {
        var missing = Path.Combine(Path.GetTempPath(), $"laneforge-missing-{Guid.NewGuid():N}", "nothing");
        var settings = Settings(missing, missing);
        settings["PluginStatusOptions:PluginDirectory"] = _plugins;
        await using var server = await HostTestServer.StartAsync(settings, Token);

        using var response = await InstallAsync(server, AgentVendorContract.Codex);

        response.StatusCode.Should().Be(HttpStatusCode.BadGateway);
        (await ProblemResponse.ReadAsync(response, Token)).ErrorCode.Should().Be(ErrorCodes.PluginInstallFailed);
    }

    private static string PluginFiles()
    {
        var directory = Directory.CreateTempSubdirectory("laneforge-plugins-").FullName;
        Directory.CreateDirectory(Path.Combine(directory, "claude-code"));
        Directory.CreateDirectory(Path.Combine(directory, "codex"));
        return directory;
    }

    [Theory]
    [InlineData(AgentVendorContract.ClaudeCode)]
    [InlineData(AgentVendorContract.Codex)]
    public async Task RemovePlugin_Should_RemoveAndRecheck_When_CliExists(AgentVendorContract vendor)
    {
        await using var server = await HostTestServer.StartAsync(Settings(FakeAgentExecutables.Claude, FakeAgentExecutables.CodexWithTrustedHooks), Token);

        using var response = await server.Client.PostAsJsonAsync(
            ApiRoutes.Plugins.Remove,
            new RemovePluginRequest(vendor),
            LaneforgeJsonContext.Default.RemovePluginRequest,
            Token);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = (await response.Content.ReadFromJsonAsync(LaneforgeJsonContext.Default.GetPluginsResponse, Token))!;
        body.Plugins.Should().NotContain(plugin => plugin.Status == PluginStatusContract.Checking);
    }

    [Fact]
    public async Task RemovePlugin_Should_Fail_When_CliIsMissing()
    {
        var missing = Path.Combine(Path.GetTempPath(), $"laneforge-missing-{Guid.NewGuid():N}", "nothing");
        await using var server = await HostTestServer.StartAsync(Settings(missing, missing), Token);

        using var response = await server.Client.PostAsJsonAsync(
            ApiRoutes.Plugins.Remove,
            new RemovePluginRequest(AgentVendorContract.ClaudeCode),
            LaneforgeJsonContext.Default.RemovePluginRequest,
            Token);

        response.StatusCode.Should().Be(HttpStatusCode.BadGateway);
        (await ProblemResponse.ReadAsync(response, Token)).ErrorCode.Should().Be(ErrorCodes.PluginRemoveFailed);
    }

    private static Task<HttpResponseMessage> InstallAsync(HostTestServer server, AgentVendorContract vendor) =>
        server.Client.PostAsJsonAsync(
            ApiRoutes.Plugins.Install,
            new InstallPluginRequest(vendor),
            LaneforgeJsonContext.Default.InstallPluginRequest,
            Token);

    private static Dictionary<string, string?> Settings(string claude, string codex) =>
        new()
        {
            ["ClaudeCodeOptions:ExecutablePath"] = claude,
            ["CodexOptions:ExecutablePath"] = codex,
            ["PluginStatusOptions:CheckOnStart"] = "false"
        };

    private static IEnumerable<(AgentVendorContract, PluginStatusContract)> Statuses(GetPluginsResponse response) =>
        response.Plugins.Select(plugin => (plugin.Vendor, plugin.Status));

    private static PluginStatusContract Status(GetPluginsResponse response, AgentVendorContract vendor) =>
        response.Plugins.Single(plugin => plugin.Vendor == vendor).Status;

    private static async Task<GetPluginsResponse> RecheckAsync(HostTestServer server)
    {
        using var response = await server.Client.PostAsync(ApiRoutes.Plugins.Recheck, null, Token);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync(LaneforgeJsonContext.Default.GetPluginsResponse, Token))!;
    }

    private static async Task<GetPluginsResponse> WaitForAsync(HostTestServer server, Func<GetPluginsResponse, bool> condition)
    {
        var deadline = DateTime.UtcNow.AddSeconds(30);
        while (true)
        {
            var response = (await server.Client.GetFromJsonAsync(ApiRoutes.Plugins.Collection, LaneforgeJsonContext.Default.GetPluginsResponse, Token))!;
            if (condition(response) || DateTime.UtcNow > deadline)
            {
                return response;
            }

            await Task.Delay(100, Token);
        }
    }
}
