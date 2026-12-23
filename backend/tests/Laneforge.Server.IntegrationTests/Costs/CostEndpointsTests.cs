using System.Net;
using System.Net.Http.Json;
using Laneforge.Agents.Models.UsageLimits;
using Laneforge.Contracts.Common;
using Laneforge.Contracts.Events;
using Laneforge.Contracts.Json;
using Laneforge.Testing.Agents;
using Laneforge.Testing.Assertions;
using Laneforge.Testing.Async;
using Laneforge.Testing.Hosting;

namespace Laneforge.Server.IntegrationTests.Costs;

public sealed class CostEndpointsTests : IAsyncLifetime
{
    private readonly FakeAgent _agent = FakeAgent.Exclusive();
    private readonly ServerHarness _server;

    public CostEndpointsTests()
    {
        _agent.UsageLimits.Returns(new UsageLimitReading(UsageLimitState.Available, "pro", [new UsageLimitWindow("w1", UsageLimitWindowKind.Session, "5h", 10, null, 300)], null, false, null));
        _server = new ServerHarness(AppHarness.Create().WithFakeAgent(_agent));
    }

    public ValueTask InitializeAsync() => _server.InitializeAsync();

    public ValueTask DisposeAsync() => _server.DisposeAsync();

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Lane_tokens_answer_the_requested_window()
    {
        var tokens = await _server.Ui.Http.GetFromJsonAsync(
            ApiRoutes.Costs.Lanes + "?from=2026-01-01T00:00:00Z&to=2026-01-01T05:00:00Z",
            ContractsJsonContext.Default.GetLaneTokensResponse,
            Token);

        tokens!.TotalTokens.Should().Be(0);
        tokens.Lanes.Should().BeEmpty();
        (tokens.To - tokens.From).Should().Be(TimeSpan.FromHours(5));
    }

    [Fact]
    public async Task Lane_tokens_accept_a_repository_filter()
    {
        var tokens = await _server.Ui.Http.GetFromJsonAsync(
            ApiRoutes.Costs.Lanes + $"?from=2026-01-01T00:00:00Z&to=2026-01-01T05:00:00Z&repositoryId={Guid.NewGuid()}",
            ContractsJsonContext.Default.GetLaneTokensResponse,
            Token);

        tokens!.Lanes.Should().BeEmpty();
    }

    [Theory]
    [InlineData("")]
    [InlineData("?from=2026-01-02T00:00:00Z&to=2026-01-01T00:00:00Z")]
    [InlineData("?from=2026-01-01T00:00:00Z&to=2026-03-01T00:00:00Z")]
    [InlineData("?from=2026-01-01T00:00:00Z&agent=nope")]
    public async Task Invalid_lane_token_queries_are_rejected(string query)
    {
        using var response = await _server.Ui.GetAsync(ApiRoutes.Costs.Lanes + query, Token);

        response.Should().BeProblem(HttpStatusCode.BadRequest, ErrorCodes.ValidationFailed);
    }

    [Fact]
    public async Task Usage_limits_list_every_agent()
    {
        var limits = await _server.Ui.Http.GetFromJsonAsync(ApiRoutes.UsageLimits.Collection, ContractsJsonContext.Default.GetUsageLimitsResponse, Token);

        limits!.Agents.Should().ContainSingle().Which.AgentId.Should().Be(_agent.Descriptor.Id.Value);
    }

    [Theory]
    [InlineData("")]
    [InlineData("?agentId=fake-exclusive")]
    public async Task Refresh_answers_with_the_limits(string query)
    {
        using var response = await _server.Ui.Http.PostAsync(ApiRoutes.UsageLimits.Refresh + query, null, Token);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await response.Content.ReadFromJsonAsync(ContractsJsonContext.Default.GetUsageLimitsResponse, Token))!.Agents.Should().ContainSingle();
    }

    [Fact]
    public async Task Refresh_for_an_unknown_agent_is_rejected()
    {
        using var response = await _server.Ui.Http.PostAsync(ApiRoutes.UsageLimits.Refresh + "?agentId=nope", null, Token);

        response.Should().HaveStatusCode(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Refresh_streams_usage_limit_updates()
    {
        await using var reader = _server.OpenEvents();
        await reader.Should().ReceiveEventAsync(ClientEventTypes.Ready, TestTimeouts.Default);
        _server.App.Time.Advance(TimeSpan.FromMinutes(1));

        using var response = await _server.Ui.Http.PostAsync(ApiRoutes.UsageLimits.Refresh, null, Token);

        await reader.Should().ReceiveEventAsync(ClientEventTypes.UsageLimitsUpdated, TestTimeouts.Default);
    }
}
