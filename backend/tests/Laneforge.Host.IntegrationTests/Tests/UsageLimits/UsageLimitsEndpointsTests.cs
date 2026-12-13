using System.Diagnostics;
using System.Text.Json;
using Laneforge.Contracts.Features.Events.Models;
using Laneforge.Contracts.Features.UsageLimits.Endpoints.GetUsageLimits;
using Laneforge.Contracts.Features.UsageLimits.Models;
using Laneforge.Host.Features.Events.Services;
using Laneforge.Host.Features.UsageLimits.Services;
using Laneforge.Core.Store.Models;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.Host.IntegrationTests.Tests.UsageLimits;

public sealed class UsageLimitsEndpointsTests
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task GetUsageLimits_Should_ReportNotReadYet_When_NothingWasRead()
    {
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);

        var response = await GetAsync(server);

        response.Providers.Select(provider => (provider.Provider, provider.State)).Should().Equal(
            (AgentVendorContract.ClaudeCode, UsageLimitStateContract.Unavailable),
            (AgentVendorContract.Codex, UsageLimitStateContract.Unavailable));
        response.Providers.Should().OnlyContain(provider => provider.Windows.Count == 0 && provider.FetchedAt == null);
    }

    [Fact]
    public async Task RefreshUsageLimits_Should_ReadBothProvidersAndPublishEvents_When_Requested()
    {
        await using var server = await HostTestServer.StartAsync(LoggedInCodex(), Token);
        using var subscription = server.GetRequiredService<ServerEventBroadcaster>().Subscribe();

        var response = await RefreshAsync(server);

        var claude = response.Providers.Single(provider => provider.Provider == AgentVendorContract.ClaudeCode);
        claude.State.Should().Be(UsageLimitStateContract.Available);
        claude.Windows.Select(window => (window.Kind, window.UsedPercent)).Should().Equal(
            (UsageLimitWindowKindContract.Session, 36d),
            (UsageLimitWindowKindContract.Weekly, 40d),
            (UsageLimitWindowKindContract.WeeklyModel, 0d));
        claude.FetchedAt.Should().NotBeNull();
        var codex = response.Providers.Single(provider => provider.Provider == AgentVendorContract.Codex);
        codex.State.Should().Be(UsageLimitStateContract.Available);
        codex.Plan.Should().Be("plus");
        codex.LimitReached.Should().BeTrue();
        codex.Credits.Should().Be(new UsageLimitCreditsContract(false, false, "0"));
        codex.Windows.Select(window => window.WindowMinutes).Should().Equal(300, 10080);

        List<UsageLimitsSnapshotContract> published = [];
        while (subscription.TryRead(out var item))
        {
            if (item.EventType == ServerEventTypes.UsageLimitsUpdated)
            {
                published.Add(JsonSerializer.Deserialize(item.Data, LaneforgeJsonContext.Default.UsageLimitsSnapshotContract)!);
            }
        }

        published.Select(snapshot => snapshot.Provider).Should().Equal(AgentVendorContract.ClaudeCode, AgentVendorContract.Codex);
    }

    [Fact]
    public async Task RefreshUsageLimits_Should_ReportSignedOut_When_CodexRequiresAuth()
    {
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);

        var response = await RefreshAsync(server, "codex");

        var codex = response.Providers.Single(provider => provider.Provider == AgentVendorContract.Codex);
        codex.State.Should().Be(UsageLimitStateContract.SignedOut);
        codex.Message.Should().NotBeNullOrEmpty();
        response.Providers.Single(provider => provider.Provider == AgentVendorContract.ClaudeCode).RefreshedAt.Should().BeNull();
    }

    [Fact]
    public async Task RefreshUsageLimits_Should_ReturnCachedSnapshot_When_CalledAgainWithinThrottle()
    {
        await using var server = await HostTestServer.StartAsync(LoggedInCodex(), Token);

        var first = await RefreshAsync(server, "claudeCode");
        var second = await RefreshAsync(server, "claudeCode");

        Claude(second).RefreshedAt.Should().Be(Claude(first).RefreshedAt);
    }

    [Fact]
    public async Task RefreshUsageLimits_Should_ReadAgain_When_LastAttemptFailedWithinThrottle()
    {
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);

        var first = Codex(await RefreshAsync(server, "codex"));
        var second = Codex(await RefreshAsync(server, "codex"));

        first.State.Should().Be(UsageLimitStateContract.SignedOut);
        second.RefreshedAt.Should().BeAfter(first.RefreshedAt!.Value);
    }

    [Fact]
    public async Task RefreshUsageLimits_Should_Reject_When_ProviderIsUnknown()
    {
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);

        using var response = await server.Client.PostAsync($"{ApiRoutes.UsageLimits.Refresh}?provider=gemini", null, Token);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task RefreshUsageLimits_Should_RejectUnknownModelVendor()
    {
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        await server.InScopeAsync(async services =>
        {
            var service = services.GetRequiredService<UsageLimitsService>();
            Func<Task> act = async () => await service.RefreshAsync((AgentVendor)int.MaxValue, true, Token);

            await act.Should().ThrowAsync<UnreachableException>();
        });
    }

    [Fact]
    public async Task GetUsageLimits_Should_ShowStoredSnapshotAsStale_When_HostRestartsWithoutRefresh()
    {
        var databasePath = Path.Combine(Path.GetTempPath(), "laneforge-tests", $"usage-{Guid.NewGuid():N}.db");
        var settings = new Dictionary<string, string?>(LoggedInCodex()) { ["StoreOptions:DatabasePath"] = databasePath };
        DateTimeOffset? fetchedAt;
        await using (var first = await HostTestServer.StartAsync(settings, Token))
        {
            fetchedAt = Claude(await RefreshAsync(first, "claudeCode")).FetchedAt;
        }

        settings["UsageLimitsOptions:StaleAfter"] = "00:00:00";
        await using var second = await HostTestServer.StartAsync(settings, Token);
        var claude = Claude(await GetAsync(second));

        claude.State.Should().Be(UsageLimitStateContract.Stale);
        claude.FetchedAt.Should().Be(fetchedAt);
        claude.RefreshedAt.Should().BeNull();
        claude.Windows.Should().HaveCount(3);
    }

    [Fact]
    public async Task CodexRateLimitsUpdated_Should_MergeIntoSnapshot_When_TurnReportsNewUsage()
    {
        using var repository = GitTestRepository.Create();
        await using var server = await HostTestServer.StartAsync(LoggedInCodex(), Token);
        await RefreshAsync(server, "codex");
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);

        var session = await AgentApi.StartAsync(server.Client, registered.Id, "codex-limits", "RATELIMIT", Token, AgentVendorContract.Codex);
        var events = await AgentApi.WaitForEventsAsync(server.Client, session.Id, list => AgentApi.IdleCount(list) == 1, Token);
        var codex = await WaitForAsync(server, snapshot => snapshot.Windows.Any(window => window.UsedPercent == 42), Token);

        codex.State.Should().Be(UsageLimitStateContract.Available);
        codex.Plan.Should().Be("plus");
        codex.Windows.Select(window => (window.Kind, window.UsedPercent)).Should().BeEquivalentTo(
            [(UsageLimitWindowKindContract.Weekly, 100d), (UsageLimitWindowKindContract.Session, 42d)]);
        events.Should().NotContain(agentEvent => agentEvent.Text != null && agentEvent.Text.Contains("rateLimits", StringComparison.Ordinal));
    }

    private static Dictionary<string, string?> LoggedInCodex() =>
        new() { ["CodexOptions:ExecutablePath"] = FakeAgentExecutables.CodexLoggedIn };

    private static UsageLimitsSnapshotContract Claude(GetUsageLimitsResponse response) =>
        response.Providers.Single(provider => provider.Provider == AgentVendorContract.ClaudeCode);

    private static UsageLimitsSnapshotContract Codex(GetUsageLimitsResponse response) =>
        response.Providers.Single(provider => provider.Provider == AgentVendorContract.Codex);

    private static async Task<GetUsageLimitsResponse> GetAsync(HostTestServer server) =>
        (await server.Client.GetFromJsonAsync(ApiRoutes.UsageLimits.Collection, LaneforgeJsonContext.Default.GetUsageLimitsResponse, Token))!;

    private static async Task<GetUsageLimitsResponse> RefreshAsync(HostTestServer server, string? provider = null)
    {
        var route = provider is null ? ApiRoutes.UsageLimits.Refresh : $"{ApiRoutes.UsageLimits.Refresh}?provider={provider}";
        using var response = await server.Client.PostAsync(route, null, Token);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync(LaneforgeJsonContext.Default.GetUsageLimitsResponse, Token))!;
    }

    private static async Task<UsageLimitsSnapshotContract> WaitForAsync(
        HostTestServer server,
        Func<UsageLimitsSnapshotContract, bool> condition,
        CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(10));
        while (true)
        {
            var codex = (await GetAsync(server)).Providers.Single(provider => provider.Provider == AgentVendorContract.Codex);
            if (condition(codex))
            {
                return codex;
            }

            await Task.Delay(50, timeout.Token);
        }
    }
}
