using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Laneforge.Agents.Exceptions;
using Laneforge.Agents.Models.Hooks;
using Laneforge.Agents.Models.Installation;
using Laneforge.Contracts.AgentCatalog.Models;
using Laneforge.Contracts.Events;
using Laneforge.Contracts.Json;
using Laneforge.Testing.Agents;
using Laneforge.Testing.Assertions;
using Laneforge.Testing.Async;
using Laneforge.Testing.Hosting;
using Laneforge.Testing.Texts;

namespace Laneforge.Server.IntegrationTests.AgentCatalog;

public sealed class AgentCatalogEndpointsTests : IAsyncLifetime
{
    private readonly FakeAgent _agent = FakeAgent.Exclusive();
    private readonly ServerHarness _server;

    public AgentCatalogEndpointsTests() => _server = new ServerHarness(AppHarness.Create().WithFakeAgent(_agent));

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private string AgentId => _agent.Descriptor.Id.Value;

    public ValueTask InitializeAsync() => _server.InitializeAsync();

    public ValueTask DisposeAsync() => _server.DisposeAsync();

    [Fact]
    public async Task Both_client_kinds_read_the_catalog()
    {
        foreach (var client in new[] { _server.Ui, _server.Cli })
        {
            var catalog = await client.Http.GetFromJsonAsync(ApiRoutes.AgentCatalog.Collection, ContractsJsonContext.Default.GetAgentCatalogResponse, Token);

            var entry = catalog!.Agents.Should().ContainSingle().Subject;
            entry.AgentId.Should().Be(AgentId);
            entry.DisplayName.Should().Be(_agent.Descriptor.DisplayName);
            entry.LiveMode.Should().Be(AgentLiveModeContract.Exclusive);
            entry.Readiness.State.Should().Be(AgentReadinessStateContract.Ready);
            entry.Hooks.Status.Should().Be(AgentHookInstallStatusContract.Installed);
            catalog.Tools.Git.Readiness.Should().Be(GitReadinessContract.Ready);
            catalog.Tools.GitHub.Should().Be(new GitHubToolContract(true, "2.60.0", true, "octocat"));
        }
    }

    [Fact]
    public async Task Only_the_app_changes_the_catalog()
    {
        using var anonymous = await _server.Anonymous.GetAsync(ApiRoutes.AgentCatalog.Collection, Token);
        using var check = await _server.Cli.Http.PostAsync(ApiRoutes.AgentCatalog.CheckFor(AgentId), null, Token);
        using var install = await _server.Cli.Http.PostAsync(ApiRoutes.AgentCatalog.HooksFor(AgentId), null, Token);
        using var remove = await _server.Cli.Http.DeleteAsync(ApiRoutes.AgentCatalog.HooksFor(AgentId), Token);

        foreach (var response in new[] { anonymous, check, install, remove })
        {
            response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        }
    }

    [Fact]
    public async Task A_check_returns_the_new_state_with_codes_and_streams_it()
    {
        await using var reader = _server.OpenEvents();
        await reader.Should().ReceiveEventAsync(ClientEventTypes.Ready, TestTimeouts.Default);
        _agent.Installation.Returns(new AgentReadiness(
            _agent.Descriptor.Id,
            AgentReadinessState.Warning,
            null,
            TestText.Of("Careful."),
            "/opt/fake",
            "1.2.3",
            null,
            [new AgentReadinessWarning(AgentReadinessWarningKind.ApiKeyBilling, TestText.Of("Careful."))],
            DateTimeOffset.UnixEpoch));

        using var response = await _server.Ui.Http.PostAsync(ApiRoutes.AgentCatalog.CheckFor(AgentId), null, Token);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var entry = JsonDocument.Parse(await response.Content.ReadAsStringAsync(Token)).RootElement;
        entry.GetProperty("readiness").GetProperty("state").GetString().Should().Be(nameof(AgentReadinessStateContract.Warning));
        entry.GetProperty("readiness").GetProperty("warnings")[0].GetProperty("message").GetProperty("code").GetString().Should().Be(TestText.Of("x").Code);
        var message = await reader.Should().ReceiveEventAsync(ClientEventTypes.AgentAvailabilityChanged, TestTimeouts.Default);
        message.Data.Should().Contain(AgentId);
    }

    [Fact]
    public async Task Hooks_are_removed_and_installed()
    {
        using var removed = await _server.Ui.Http.DeleteAsync(ApiRoutes.AgentCatalog.HooksFor(AgentId), Token);
        (await ReadAsync(removed)).Hooks.Status.Should().Be(AgentHookInstallStatusContract.NotInstalled);

        using var installed = await _server.Ui.Http.PostAsync(ApiRoutes.AgentCatalog.HooksFor(AgentId), null, Token);
        (await ReadAsync(installed)).Hooks.Status.Should().Be(AgentHookInstallStatusContract.Installed);
    }

    [Fact]
    public async Task A_failed_hook_install_is_a_problem_with_its_reason()
    {
        _agent.Hooks.WithInstallState(new AgentHookInstallState(AgentHookInstallStatus.NotInstalled, null));
        _agent.Hooks.ChangeFailure = new AgentHookInstallException(_agent.Descriptor.Id, "Broken.", new AgentFailure(AgentFailureReason.CommandFailed));

        using var response = await _server.Ui.Http.PostAsync(ApiRoutes.AgentCatalog.HooksFor(AgentId), null, Token);

        response.Should().BeProblem(HttpStatusCode.BadGateway, ErrorCodes.PluginInstallFailed);
    }

    [Fact]
    public async Task Unknown_agents_are_not_found()
    {
        using var response = await _server.Ui.Http.PostAsync(ApiRoutes.AgentCatalog.CheckFor("nope"), null, Token);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    private static async Task<AgentCatalogEntryContract> ReadAsync(HttpResponseMessage response)
    {
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        return (await response.Content.ReadFromJsonAsync(ContractsJsonContext.Default.AgentCatalogEntryContract, Token))!;
    }
}
