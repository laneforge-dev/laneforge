using Laneforge.Agents.Models.UsageLimits;
using Laneforge.App.Costs.UsageLimits;
using Laneforge.App.Costs.UsageLimits.Get;
using Laneforge.App.Costs.UsageLimits.Refresh;
using Laneforge.App.IntegrationTests.Sessions.Support;
using Laneforge.App.IntegrationTests.Support;
using Laneforge.Contracts.Costs.Models;
using Laneforge.Testing.Agents;
using Laneforge.Testing.Async;
using Laneforge.Testing.Hosting;
using Laneforge.Testing.Texts;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.App.IntegrationTests.UsageLimits;

public sealed class UsageLimitsPollTests
{
    private static readonly TimeSpan CheckInterval = TimeSpan.FromMinutes(1);
    private static readonly TimeSpan RefreshInterval = TimeSpan.FromMinutes(5);

    private static readonly UsageLimitReading Good = new(
        UsageLimitState.Available,
        "pro",
        [new UsageLimitWindow("w1", UsageLimitWindowKind.Session, null, 20, null, 300)],
        null,
        false,
        null);

    [Theory]
    [InlineData(false, 0)]
    [InlineData(true, 12)]
    public async Task An_idle_hour_probes_only_while_a_ui_is_connected(bool connected, int probes)
    {
        var agent = FakeAgent.Exclusive();
        agent.UsageLimits.Returns(Good);
        var ui = new UiConnection { Connected = connected };
        await using var harness = AppHarness.Create().WithFakeAgent(agent).WithUiConnection(ui).WithoutUsageLimitsRefreshJob().Build();
        await harness.InitializeAsync();

        for (var elapsed = TimeSpan.Zero; elapsed < TimeSpan.FromHours(1); elapsed += CheckInterval)
        {
            await RefreshAsync(harness);
            harness.Time.Advance(CheckInterval);
        }

        agent.UsageLimits.Reads.Should().Be(probes);
    }

    [Fact]
    public async Task A_manual_refresh_probes_without_a_ui()
    {
        var agent = FakeAgent.Exclusive();
        agent.UsageLimits.Returns(Good);
        var ui = new UiConnection();
        await using var harness = AppHarness.Create().WithFakeAgent(agent).WithUiConnection(ui).Build();
        await harness.InitializeAsync();

        var refreshed = await harness.SendAsync(new RefreshUsageLimitsCommand(null));

        agent.UsageLimits.Reads.Should().Be(1);
        refreshed.Agents.Single().Plan.Should().Be("pro");
    }

    [Fact]
    public async Task A_push_moves_the_next_refresh()
    {
        var agent = FakeAgent.Exclusive();
        agent.UsageLimits.AddUpdate(Good);
        var ui = new UiConnection();
        await using var harness = AppHarness.Create().WithFakeAgent(agent).WithUiConnection(ui).Build();
        await harness.InitializeAsync();

        await Eventually.UntilAsync(() => State(harness).Get(agent.Descriptor.Id).LastGood is not null, cancellationToken: TestContext.Current.CancellationToken);

        var entry = State(harness).Get(agent.Descriptor.Id);
        entry.NextRefreshAt.Should().Be(entry.FetchedAt!.Value + RefreshInterval);
        agent.UsageLimits.Reads.Should().Be(0);
    }

    [Fact]
    public async Task Loading_due_limits_after_connecting_triggers_one_probe()
    {
        var agent = FakeAgent.Exclusive();
        agent.UsageLimits.Returns(Good);
        var ui = new UiConnection();
        await using var harness = AppHarness.Create().WithFakeAgent(agent).WithUiConnection(ui).Build();
        await harness.InitializeAsync();
        await RefreshAsync(harness);
        agent.UsageLimits.Reads.Should().Be(0);

        var release = new TaskCompletionSource();
        agent.UsageLimits.HoldReads(release.Task);
        ui.Connected = true;
        var first = await harness.QueryAsync(new GetUsageLimitsQuery());

        first.Agents.Single().Plan.Should().BeNull();
        release.SetResult();
        await Eventually.UntilAsync(() => State(harness).Get(agent.Descriptor.Id).LastGood is not null, cancellationToken: TestContext.Current.CancellationToken);
        await harness.QueryAsync(new GetUsageLimitsQuery());
        await RefreshAsync(harness);
        agent.UsageLimits.Reads.Should().Be(1);
    }

    [Fact]
    public async Task A_reached_limit_shows_as_reset_and_is_probed_right_after_the_reset_despite_failures()
    {
        var agent = FakeAgent.Exclusive();
        var ui = new UiConnection { Connected = true };
        await using var harness = AppHarness.Create().WithFakeAgent(agent).WithUiConnection(ui).WithoutUsageLimitsRefreshJob().Build();
        await harness.InitializeAsync();
        var resetsAt = harness.Time.GetUtcNow().AddMinutes(12);
        agent.UsageLimits.Returns(Good with
        {
            Windows = [new UsageLimitWindow("claude:session", UsageLimitWindowKind.Session, null, 100, resetsAt, 300), new UsageLimitWindow("claude:weekly", UsageLimitWindowKind.Weekly, null, 36, resetsAt.AddDays(3), 10080)],
            LimitReached = true
        });
        await RefreshAsync(harness);
        agent.UsageLimits.Returns(UsageLimitReading.Failed(UsageLimitState.Unavailable, TestText.Of("down")));

        for (var elapsed = TimeSpan.Zero; elapsed < TimeSpan.FromMinutes(12); elapsed += CheckInterval)
        {
            harness.Time.Advance(CheckInterval);
            await RefreshAsync(harness);
        }

        var reset = (await harness.QueryAsync(new GetUsageLimitsQuery())).Agents.Single();
        reset.LimitReached.Should().BeFalse();
        reset.State.Should().Be(UsageLimitStateContract.Stale);
        reset.Windows[0].Should().Match<UsageLimitWindowContract>(window => window.UsedPercent == 0 && window.ResetsAt == null && window.Status == UsageLimitWindowStatusContract.Reset);
        reset.Windows[1].UsedPercent.Should().Be(36);
        var readsBeforeReset = agent.UsageLimits.Reads;

        harness.Time.Advance(TimeSpan.FromSeconds(30));
        await RefreshAsync(harness);

        agent.UsageLimits.Reads.Should().Be(readsBeforeReset + 1);
    }

    private static async Task RefreshAsync(AppHarness harness)
    {
        await using var scope = harness.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<UsageLimitsRefresher>().RunAsync(TestContext.Current.CancellationToken);
    }

    private static UsageLimitsState State(AppHarness harness) => harness.Services.GetRequiredService<UsageLimitsState>();
}
