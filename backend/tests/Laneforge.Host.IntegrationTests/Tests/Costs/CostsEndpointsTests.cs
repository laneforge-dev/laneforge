using System.Net.Http.Json;
using Laneforge.Contracts.Features.Costs.Endpoints.UpdateBudgets;
using Laneforge.Contracts.Features.Costs.Models;
using Laneforge.Contracts.Features.LaneDeletions.Endpoints.DeleteLane;

namespace Laneforge.Host.IntegrationTests.Tests.Costs;

public sealed class CostsEndpointsTests
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task GetCosts_Should_SumReportedAndEstimatedCosts_When_ManagedAndObservedAgentsRan()
    {
        using var repository = GitTestRepository.Create();
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);
        await HostApi.SetDiscoveryAsync(server.Client, true, Token);
        var managed = await AgentApi.StartAsync(server.Client, registered.Id, "paid-lane", "hello", Token);
        await AgentApi.WaitForEventsAsync(server.Client, managed.Id, list => AgentApi.IdleCount(list) == 1, Token);

        var sessionId = Guid.NewGuid().ToString();
        var log = ObservedLogs.ClaudeLogPath(server.ClaudeProjectsPath, repository.Path, sessionId);
        await File.WriteAllTextAsync(
            log,
            ObservedLogs.ClaudeUser(sessionId, repository.Path, "Explain the parser")
            + ClaudeAssistantWithUsage(sessionId, repository.Path, "msg_1", 1_000_000, 100_000),
            Token);
        var observed = await AgentApi.WaitForSessionAsync(
            server.Client,
            candidate => candidate.ExternalSessionId == sessionId && candidate.TotalCostUsd is not null,
            Token);

        var summary = await GetCostsAsync(server.Client);

        var observedEvents = await AgentApi.GetEventsAsync(server.Client, observed.Id, Token);
        observedEvents.Should().ContainSingle(agentEvent => agentEvent.Kind == AgentEventKindContract.Usage)
            .Which.Usage!.ContextWindow.Should().Be(1_000_000);
        observed.CostEstimated.Should().BeTrue();
        observed.TotalCostUsd.Should().BeApproximately(2 + 1, 1e-9);
        summary.TotalUsd.Should().BeApproximately(3.01, 1e-6);
        summary.EstimatedUsd.Should().BeApproximately(3, 1e-6);
        summary.Agents.Select(bucket => bucket.Key).Should().BeEquivalentTo([managed.Id.ToString(), observed.Id.ToString()]);
        summary.Repositories.Should().ContainSingle().Which.Label.Should().Be(registered.Name);
        summary.Lanes.Select(bucket => bucket.Label).Should().BeEquivalentTo(["paid-lane", "No lane"]);
        summary.Models.Should().Contain(bucket => bucket.Key == "claude-sonnet-5-5");
        summary.Days.Should().NotBeEmpty();
        summary.PricesAsOf.Should().NotBeNullOrEmpty();
        summary.Budgets.Should().BeEmpty();
    }

    [Fact]
    public async Task GetCosts_Should_ClassifyLaneYieldFromGitHistory()
    {
        using var repository = GitTestRepository.Create();
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);
        var merged = await AgentApi.StartAsync(server.Client, registered.Id, "merged-lane", "hello", Token);
        var abandoned = await AgentApi.StartAsync(server.Client, registered.Id, "removed-lane", "hello", Token);
        await AgentApi.WaitForEventsAsync(server.Client, merged.Id, list => AgentApi.IdleCount(list) == 1, Token);
        await AgentApi.WaitForEventsAsync(server.Client, abandoned.Id, list => AgentApi.IdleCount(list) == 1, Token);

        repository.WriteFile("merged.txt", "implemented", merged.Cwd);
        repository.CommitAll("Implement feature", merged.Cwd);
        repository.WriteFile("removed.txt", "discarded", abandoned.Cwd);
        repository.CommitAll("Discard this change", abandoned.Cwd);

        var beforeMerge = await GetCostsAsync(server.Client);
        beforeMerge.Lanes.Should().OnlyContain(bucket => bucket.Yield == LaneYieldContract.Ambiguous);

        repository.Git(null, "merge", "--no-ff", "--no-edit", "lf/merged-lane");
        var afterMerge = await GetCostsAsync(server.Client);
        afterMerge.Lanes.Single(bucket => bucket.Label == "merged-lane").Yield.Should().Be(LaneYieldContract.Productive);

        repository.Git(null, "revert", "--no-edit", "-m", "1", "HEAD");
        await AgentApi.StopAsync(server.Client, abandoned.Id, Token);
        repository.Git(null, "worktree", "remove", abandoned.Cwd);
        repository.Git(null, "branch", "-D", "lf/removed-lane");
        var afterRevert = await GetCostsAsync(server.Client);
        afterRevert.Lanes.Single(bucket => bucket.Label == "merged-lane").Yield.Should().Be(LaneYieldContract.Reverted);
        afterRevert.Lanes.Single(bucket => bucket.Label == "removed-lane").Yield.Should().Be(LaneYieldContract.Abandoned);
    }

    [Fact]
    public async Task GetCosts_Should_ReturnHoursSessionsAndPreviousTotals_When_RangeIsOneDay()
    {
        using var repository = GitTestRepository.Create();
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);
        var merged = await AgentApi.StartAsync(server.Client, registered.Id, "merged-row", "hello", Token);
        await AgentApi.WaitForEventsAsync(server.Client, merged.Id, list => AgentApi.IdleCount(list) == 1, Token);
        repository.WriteFile("merged.txt", "done", merged.Cwd);
        repository.CommitAll("Implement", merged.Cwd);
        repository.Git(null, "merge", "--no-ff", "--no-edit", "lf/merged-row");
        var to = DateTimeOffset.UtcNow.AddMinutes(5);
        var range = $"from={Uri.EscapeDataString(to.AddDays(-1).ToString("O"))}&to={Uri.EscapeDataString(to.ToString("O"))}";

        var day = await GetCostsAsync(server.Client, range);
        var week = await GetCostsAsync(server.Client, $"from={Uri.EscapeDataString(to.AddDays(-7).ToString("O"))}&to={Uri.EscapeDataString(to.ToString("O"))}");
        var codexOnly = await GetCostsAsync(server.Client, $"{range}&vendor=Codex");
        using var invalid = await server.Client.GetAsync($"{ApiRoutes.Costs.Summary}?vendor=gemini", Token);

        day.Hours.Should().NotBeEmpty();
        day.Hours.Sum(bucket => bucket.CostUsd).Should().BeApproximately(day.TotalUsd, 1e-9);
        week.Hours.Should().BeEmpty();
        var row = day.Sessions.Should().ContainSingle().Subject;
        row.AgentId.Should().Be(merged.Id);
        row.Title.Should().Be("hello");
        row.RepositoryId.Should().Be(registered.Id);
        row.Vendor.Should().Be(AgentVendorContract.ClaudeCode);
        row.CostUsd.Should().BeApproximately(0.01, 1e-9);
        row.Outcome.Should().Be(CostSessionOutcomeContract.Merged);
        day.Previous.To.Should().Be(day.From);
        day.Previous.TotalUsd.Should().Be(0);
        day.RetryCostUsd.Should().Be(0);
        codexOnly.TotalUsd.Should().Be(0);
        codexOnly.Sessions.Should().BeEmpty();
        invalid.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task ApplyCostInsight_Should_EnableSettingDefault_When_InsightMapsToSetting()
    {
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);

        using var concise = await server.Client.PostAsync(InsightRoute("verboseResponses"), null, Token);
        using var compact = await server.Client.PostAsync(InsightRoute("verboseCommandOutput"), null, Token);
        using var unknown = await server.Client.PostAsync(InsightRoute("lowCache"), null, Token);
        var settings = await compact.Content.ReadFromJsonAsync(LaneforgeJsonContext.Default.SettingsContract, Token);

        concise.StatusCode.Should().Be(HttpStatusCode.OK);
        settings!.ConciseResponses.Should().BeTrue();
        settings.CompactCommandOutput.Should().BeTrue();
        unknown.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await ProblemResponse.ReadAsync(unknown, Token)).ErrorCode.Should().Be(ErrorCodes.CostInsightNotApplicable);
    }

    [Fact]
    public async Task GetCosts_Should_HideInsight_When_ItsOptimizationWasApplied()
    {
        using var repository = GitTestRepository.Create();
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        await HostApi.RegisterAsync(server.Client, repository.Path, Token);
        await HostApi.SetDiscoveryAsync(server.Client, true, Token);
        var sessionId = Guid.NewGuid().ToString();
        var output = new string('x', 8192);
        var log = string.Concat(Enumerable.Range(0, 3).Select(index =>
            ObservedLogs.ClaudeBash(sessionId, repository.Path, $"tool_{index}", "dotnet test")
            + ObservedLogs.ClaudeToolResult(sessionId, repository.Path, $"tool_{index}", false, output)));
        await File.WriteAllTextAsync(
            ObservedLogs.ClaudeLogPath(server.ClaudeProjectsPath, repository.Path, sessionId),
            ObservedLogs.ClaudeUser(sessionId, repository.Path, "Run the tests") + log,
            Token);
        await AgentApi.WaitForSessionAsync(server.Client, candidate => candidate.ExternalSessionId == sessionId, Token);
        await server.ScanObservedSessionsAsync(Token);
        var before = await GetCostsAsync(server.Client);

        using var apply = await server.Client.PostAsync(InsightRoute("verboseCommandOutput"), null, Token);
        var after = await GetCostsAsync(server.Client);

        before.Insights.Should().Contain(insight => insight.Kind == "verboseCommandOutput");
        apply.StatusCode.Should().Be(HttpStatusCode.OK);
        after.Insights.Should().NotContain(insight => insight.Kind == "verboseCommandOutput");
    }

    private static string InsightRoute(string kind) => ApiRoutes.Costs.ApplyInsight.Replace("{kind}", kind);

    [Fact]
    public async Task UpdateBudgets_Should_StoreLimits_And_StopManagedAgent_When_AgentBudgetIsReached()
    {
        using var repository = GitTestRepository.Create();
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);

        using var update = await server.Client.PutAsJsonAsync(
            ApiRoutes.Costs.Budgets,
            new UpdateBudgetsRequest(5, null, 100, 0.015),
            Token);
        var stored = await update.Content.ReadFromJsonAsync(LaneforgeJsonContext.Default.BudgetSettingsContract, Token);

        update.StatusCode.Should().Be(HttpStatusCode.OK);
        stored.Should().Be(new BudgetSettingsContract(5, null, 100, 0.015, 80, BudgetLimitActionContract.WarnOnly));

        var session = await AgentApi.StartAsync(server.Client, registered.Id, "capped", "hello", Token);
        await AgentApi.WaitForEventsAsync(server.Client, session.Id, list => AgentApi.IdleCount(list) == 1, Token);
        using var message = await AgentApi.PostMessageAsync(server.Client, session.Id, "again", Token);
        var events = await AgentApi.WaitForEventsAsync(
            server.Client,
            session.Id,
            list => list.Any(agentEvent => agentEvent.Text?.StartsWith("Stopped: this agent reached its budget", StringComparison.Ordinal) == true),
            Token);
        await AgentApi.WaitForSessionAsync(
            server.Client,
            candidate => candidate.Id == session.Id && candidate is { Status: AgentSessionStatusContract.Stopped, IsLive: false },
            Token);

        events.Should().Contain(agentEvent => agentEvent.Kind == AgentEventKindContract.Error && agentEvent.IsError);

        var summary = await GetCostsAsync(server.Client);
        summary.BudgetSettings.Should().Be(stored);
        summary.Budgets.Select(budget => budget.Period).Should().Equal(BudgetPeriodContract.Day, BudgetPeriodContract.Month);
        summary.Budgets[0].SpentUsd.Should().BeApproximately(0.02, 1e-6);
    }

    [Fact]
    public async Task GetCosts_Should_CountOnlyRegisteredRepositoriesAndDeletedLanes_When_RepositoryWasRemoved()
    {
        using var kept = GitTestRepository.Create();
        using var removed = GitTestRepository.Create();
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var keptRepository = await HostApi.RegisterAsync(server.Client, kept.Path, Token);
        var removedRepository = await HostApi.RegisterAsync(server.Client, removed.Path, Token);
        using var budget = await server.Client.PutAsJsonAsync(ApiRoutes.Costs.Budgets, new UpdateBudgetsRequest(5, null, null, null), Token);
        budget.EnsureSuccessStatusCode();
        var open = await StartIdleAsync(server, keptRepository.Id, "open-lane");
        var deleted = await StartIdleAsync(server, keptRepository.Id, "deleted-lane");
        var hidden = await StartIdleAsync(server, removedRepository.Id, "hidden-lane");
        var before = await GetCostsAsync(server.Client);

        await LaneDeletionApi.DeleteAsync(server.Client, keptRepository.Id, "branch:lf/deleted-lane", new DeleteLaneRequest(true, false, false), Token);
        using var removal = await server.Client.DeleteAsync(HostApi.Route(ApiRoutes.Repositories.ById, removedRepository.Id), Token);
        removal.EnsureSuccessStatusCode();
        var after = await GetCostsAsync(server.Client);
        var statuses = await server.Client.GetFromJsonAsync(
            $"{ApiRoutes.Costs.Budgets}?tzOffset=0",
            LaneforgeJsonContext.Default.BudgetStatusContractArray,
            Token);

        var hiddenCost = before.Sessions!.Single(row => row.AgentId == hidden.Id).CostUsd;
        hiddenCost.Should().BeGreaterThan(0);
        after.TotalUsd.Should().BeApproximately(before.TotalUsd - hiddenCost, 1e-9);
        after.Sessions!.Select(row => (row.AgentId, row.Deleted)).Should().BeEquivalentTo([(open.Id, false), (deleted.Id, true)]);
        after.Sessions!.Sum(row => row.CostUsd).Should().BeApproximately(after.TotalUsd, 1e-9);
        after.Days.Sum(bucket => bucket.CostUsd).Should().BeApproximately(after.TotalUsd, 1e-9);
        after.Models.Sum(bucket => bucket.CostUsd).Should().BeApproximately(after.TotalUsd, 1e-9);
        after.Repositories.Should().ContainSingle().Which.Key.Should().Be(keptRepository.Id.ToString());
        after.Budgets.Should().ContainSingle().Which.SpentUsd.Should().BeApproximately(after.TotalUsd, 1e-9);
        statuses.Should().ContainSingle().Which.SpentUsd.Should().BeApproximately(after.TotalUsd, 1e-9);
    }

    [Fact]
    public async Task UpdateBudgets_Should_Return400_When_LimitIsNegative()
    {
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);

        using var response = await server.Client.PutAsJsonAsync(
            ApiRoutes.Costs.Budgets,
            new UpdateBudgetsRequest(-1, null, null, null),
            Token);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await ProblemResponse.ReadAsync(response, Token)).ErrorFields.Should().Equal("DailyUsd");
    }

    [Fact]
    public async Task GetBudgets_Should_ReturnCurrentStatuses_WithoutLoadingCostReport()
    {
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        using var update = await server.Client.PutAsJsonAsync(
            ApiRoutes.Costs.Budgets,
            new UpdateBudgetsRequest(5, null, null, null),
            Token);
        update.EnsureSuccessStatusCode();

        var statuses = await server.Client.GetFromJsonAsync(
            $"{ApiRoutes.Costs.Budgets}?tzOffset=60",
            LaneforgeJsonContext.Default.BudgetStatusContractArray,
            Token);

        statuses.Should().ContainSingle();
        statuses![0].Period.Should().Be(BudgetPeriodContract.Day);
        statuses[0].SpentUsd.Should().Be(0);
        statuses[0].State.Should().Be(BudgetStateContract.Under);
    }

    [Fact]
    public async Task GetCosts_Should_Return400_When_FromIsAfterTo()
    {
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);

        using var response = await server.Client.GetAsync(
            $"{ApiRoutes.Costs.Summary}?from=2026-11-25T00:00:00Z&to=2026-11-24T00:00:00Z",
            Token);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await ProblemResponse.ReadAsync(response, Token)).ErrorFields.Should().Equal("from");
    }

    private static async Task<AgentSessionContract> StartIdleAsync(HostTestServer server, Guid repositoryId, string lane)
    {
        var started = await AgentApi.StartAsync(server.Client, repositoryId, lane, "hello", Token);
        await AgentApi.WaitForEventsAsync(server.Client, started.Id, list => AgentApi.IdleCount(list) == 1, Token);
        return started;
    }

    private static async Task<CostSummaryContract> GetCostsAsync(HttpClient client, string? query = null) =>
        (await client.GetFromJsonAsync(
            $"{ApiRoutes.Costs.Summary}?tzOffset=0{(query is null ? "" : "&" + query)}",
            LaneforgeJsonContext.Default.CostSummaryContract,
            Token))!;

    private static string ClaudeAssistantWithUsage(string sessionId, string cwd, string messageId, long input, long output) =>
        "{\"type\":\"assistant\",\"cwd\":\"" + System.Text.Json.JsonEncodedText.Encode(cwd).Value + "\",\"sessionId\":\"" + sessionId + "\",\"isSidechain\":false,\"timestamp\":\""
        + DateTimeOffset.UtcNow.ToString("O", System.Globalization.CultureInfo.InvariantCulture)
        + "\",\"message\":{\"id\":\"" + messageId + "\",\"model\":\"claude-sonnet-5-5\",\"role\":\"assistant\",\"content\":[{\"type\":\"text\",\"text\":\"Sure.\"}],"
        + "\"usage\":{\"input_tokens\":" + input + ",\"output_tokens\":" + output + "}}}\n";
}
