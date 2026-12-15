using System.Net;
using System.Net.Http.Json;
using Laneforge.Agents.Models.UsageLimits;
using Laneforge.App.Costs.Insights.Rules;
using Laneforge.Contracts.Common;
using Laneforge.Contracts.Costs.Models;
using Laneforge.Contracts.Costs.Requests;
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
    public async Task Costs_default_to_the_last_thirty_days()
    {
        var summary = await _server.Ui.Http.GetFromJsonAsync(ApiRoutes.Costs.Summary, ContractsJsonContext.Default.CostSummaryContract, Token);

        summary!.TotalUsd.Should().Be(0);
        (summary.To - summary.From).Should().Be(TimeSpan.FromDays(30));
    }

    [Theory]
    [InlineData("?tzOffset=900")]
    [InlineData("?from=2026-01-02T00:00:00Z&to=2026-01-01T00:00:00Z")]
    [InlineData("?agent=nope")]
    public async Task Invalid_report_queries_are_rejected(string query)
    {
        using var response = await _server.Ui.GetAsync(ApiRoutes.Costs.Summary + query, Token);

        response.Should().BeProblem(HttpStatusCode.BadRequest, ErrorCodes.ValidationFailed);
    }

    [Fact]
    public async Task Budgets_round_trip_with_their_actions()
    {
        var request = new UpdateBudgetsRequest(5, BudgetLimitActionContract.Warn, 20, BudgetLimitActionContract.Block, null, BudgetLimitActionContract.Stop, 2, BudgetLimitActionContract.Block, 60);

        using var put = await _server.Ui.Http.PutAsJsonAsync(ApiRoutes.Costs.Budgets, request, ContractsJsonContext.Default.UpdateBudgetsRequest, Token);
        put.StatusCode.Should().Be(HttpStatusCode.OK);
        var saved = await put.Content.ReadFromJsonAsync(ContractsJsonContext.Default.BudgetSettingsContract, Token);
        var statuses = await _server.Ui.Http.GetFromJsonAsync(ApiRoutes.Costs.Budgets, ContractsJsonContext.Default.IReadOnlyListBudgetStatusContract, Token);

        saved.Should().Be(new BudgetSettingsContract(5, BudgetLimitActionContract.Warn, 20, BudgetLimitActionContract.Block, null, BudgetLimitActionContract.Stop, 2, BudgetLimitActionContract.Block, 60));
        statuses!.Select(status => status.AtLimit).Should().Equal(BudgetLimitActionContract.Warn, BudgetLimitActionContract.Block);
    }

    [Fact]
    public async Task Applying_an_insight_changes_settings()
    {
        using var response = await _server.Ui.Http.PostAsync(ApiRoutes.Costs.ApplyInsight.Replace("{kind}", VerboseResponsesRule.Kind), null, Token);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Unknown_insight_is_not_applicable()
    {
        using var response = await _server.Ui.Http.PostAsync(ApiRoutes.Costs.ApplyInsight.Replace("{kind}", "lowCache"), null, Token);

        response.Should().BeProblem(HttpStatusCode.NotFound, ErrorCodes.CostInsightNotApplicable);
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
