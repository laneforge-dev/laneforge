using System.Net;
using System.Net.Http.Json;
using Laneforge.Agents.Models.Catalog;
using Laneforge.Contracts.AgentCatalog.Models;
using Laneforge.Contracts.AgentCatalog.Responses;
using Laneforge.Contracts.Json;
using Laneforge.Testing.Agents;
using Laneforge.Testing.Hosting;

namespace Laneforge.Server.IntegrationTests.AgentCatalog;

public sealed class AgentModelsEndpointsTests : IAsyncLifetime
{
    private readonly FakeAgent _agent = FakeAgent.Exclusive();
    private readonly FakeAgent _failing = FakeAgent.Shared();
    private readonly ServerHarness _server;

    public AgentModelsEndpointsTests() => _server = new ServerHarness(AppHarness.Create().WithFakeAgent(_agent).WithFakeAgent(_failing));

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    public ValueTask InitializeAsync() => _server.InitializeAsync();

    public ValueTask DisposeAsync() => _server.DisposeAsync();

    [Fact]
    public async Task Models_list_each_agent_and_degrade_when_one_fails()
    {
        _agent.Models.Catalog = new AgentModelCatalog(
            [AgentEfforts.Low, AgentEfforts.Max],
            [new AgentModel("opus", "Opus 5.5", [AgentEfforts.Low, AgentEfforts.Max]), new AgentModel("haiku", "Haiku 5.5", [])]);
        _failing.Models.Failure = new IOException("unreachable");

        var response = await _server.Ui.Http.GetFromJsonAsync(ApiRoutes.AgentCatalog.Models, ContractsJsonContext.Default.GetAgentModelsResponse, Token);

        response!.Agents.Should().HaveCount(2);
        var ready = response.Agents.Single(entry => entry.AgentId == _agent.Descriptor.Id.Value);
        ready.DefaultEffortLevels.Should().Equal("low", "max");
        ready.Models.Should().HaveCount(2);
        ready.Models[0].Should().BeEquivalentTo(new AgentModelContract("opus", "Opus 5.5", true, ["low", "max"]));
        ready.Models[1].SupportsEffort.Should().BeFalse();
        var degraded = response.Agents.Single(entry => entry.AgentId == _failing.Descriptor.Id.Value);
        degraded.Models.Should().BeEmpty();
        degraded.DefaultEffortLevels.Should().BeEmpty();
    }

    [Fact]
    public async Task Models_are_cached_until_a_refresh()
    {
        _agent.Models.Catalog = Catalog("opus");

        await GetAsync();
        _agent.Models.Catalog = Catalog("sonnet");
        var cached = await GetAsync();

        _agent.Models.Calls.Should().Be(1);
        Entry(cached, _agent).Models.Single().Id.Should().Be("opus");

        var refreshed = await RefreshAsync();

        _agent.Models.Calls.Should().Be(2);
        Entry(refreshed, _agent).Models.Single().Id.Should().Be("sonnet");
        Entry(await GetAsync(), _agent).Models.Single().Id.Should().Be("sonnet");
        _agent.Models.Calls.Should().Be(2);
    }

    [Fact]
    public async Task Failed_refresh_keeps_the_cached_catalog_and_reports_the_agent()
    {
        _agent.Models.Catalog = Catalog("opus");
        _failing.Models.Catalog = Catalog("luna");
        await GetAsync();
        _failing.Models.Failure = new IOException("unreachable");

        var refreshed = await RefreshAsync();

        refreshed.FailedAgents.Should().Equal(_failing.Descriptor.Id.Value);
        Entry(refreshed, _failing).Models.Single().Id.Should().Be("luna");
        Entry(refreshed, _agent).Models.Single().Id.Should().Be("opus");
        Entry(await GetAsync(), _failing).Models.Single().Id.Should().Be("luna");
    }

    [Fact]
    public async Task Models_need_a_client_token()
    {
        using var anonymous = await _server.Anonymous.GetAsync(ApiRoutes.AgentCatalog.Models, Token);

        anonymous.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    private async Task<GetAgentModelsResponse> GetAsync() =>
        (await _server.Ui.Http.GetFromJsonAsync(ApiRoutes.AgentCatalog.Models, ContractsJsonContext.Default.GetAgentModelsResponse, Token))!;

    private async Task<GetAgentModelsResponse> RefreshAsync()
    {
        using var response = await _server.Ui.Http.PostAsync(ApiRoutes.AgentCatalog.ModelsRefresh, null, Token);
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        return (await response.Content.ReadFromJsonAsync(ContractsJsonContext.Default.GetAgentModelsResponse, Token))!;
    }

    private static AgentModelsContract Entry(GetAgentModelsResponse response, FakeAgent agent) =>
        response.Agents.Single(entry => entry.AgentId == agent.Descriptor.Id.Value);

    private static AgentModelCatalog Catalog(string id) => new([], [new AgentModel(id, id, [])]);
}
