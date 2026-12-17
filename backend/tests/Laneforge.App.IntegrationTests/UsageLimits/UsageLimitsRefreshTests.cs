using Laneforge.Testing.Texts;
using Laneforge.Agents.Models.Identity;
using Laneforge.Agents.Models.UsageLimits;
using Laneforge.App.Costs.UsageLimits;
using Laneforge.App.Costs.UsageLimits.Get;
using Laneforge.App.Costs.UsageLimits.Refresh;
using Laneforge.App.IntegrationTests.Sessions.Support;
using Laneforge.App.Persistence;
using Laneforge.App.Sessions.Start;
using Laneforge.Contracts.Costs.Models;
using Laneforge.Contracts.Events;
using Laneforge.Testing.Agents;
using Laneforge.Testing.Assertions;
using Laneforge.Testing.Async;
using Laneforge.Testing.Hosting;
using Laneforge.Testing.Store;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.App.IntegrationTests.UsageLimits;

public sealed class UsageLimitsRefreshTests
{
    private static readonly UsageLimitReading Good = new(
        UsageLimitState.Available,
        "pro",
        [new UsageLimitWindow("w1", UsageLimitWindowKind.Session, null, 20, null, 300)],
        null,
        false,
        null);

    [Fact]
    public async Task Startup_reads_persists_and_publishes()
    {
        var agent = FakeAgent.Exclusive();
        agent.UsageLimits.Returns(Good);
        await using var harness = await StartAsync(agent);

        await UntilSnapshotsAsync(harness, 1);

        harness.ClientEvents.Should().HavePublished<UsageLimitsUpdatedEvent>(updated => updated.Snapshot.AgentId == agent.Descriptor.Id.Value && updated.Snapshot.Plan == "pro");
        var view = await harness.QueryAsync(new GetUsageLimitsQuery());
        view.Agents.Should().Contain(snapshot => snapshot.AgentId == agent.Descriptor.Id.Value && snapshot.State == UsageLimitStateContract.Available);
    }

    [Fact]
    public async Task Startup_loads_stored_snapshots()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var store = await TestStore.CreateAsync(cancellationToken);
        var first = FakeAgent.Exclusive();
        first.UsageLimits.Returns(Good);
        await using (var harness = await StartAsync(first, store))
        {
            await UntilSnapshotsAsync(harness, 1);
        }

        var second = FakeAgent.Exclusive();
        second.UsageLimits.Returns(UsageLimitReading.Failed(UsageLimitState.Unavailable, TestText.Of("down")));
        await using var restarted = await StartAsync(second, store);

        var snapshot = (await restarted.QueryAsync(new GetUsageLimitsQuery())).Agents.Single(item => item.AgentId == second.Descriptor.Id.Value);
        snapshot.Plan.Should().Be("pro");
        snapshot.Windows.Should().ContainSingle();
    }

    [Fact]
    public async Task Due_refresh_runs_on_the_interval()
    {
        var agent = FakeAgent.Exclusive();
        agent.UsageLimits.Returns(Good);
        await using var harness = await StartAsync(agent);
        await UntilSnapshotsAsync(harness, 1);

        agent.UsageLimits.Returns(Good with { Plan = "max" });

        await Eventually.UntilAsync(() =>
        {
            if (State(harness).Get(agent.Descriptor.Id).LastGood?.Plan == "max")
            {
                return true;
            }

            harness.Time.Advance(TimeSpan.FromMinutes(1));
            return false;
        }, cancellationToken: TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task Failure_backs_off_and_keeps_nothing()
    {
        var agent = FakeAgent.Exclusive();
        agent.UsageLimits.Returns(UsageLimitReading.Failed(UsageLimitState.Unavailable, TestText.Of("executable not found")));
        await using var harness = await StartAsync(agent);

        await Eventually.UntilAsync(() => State(harness).Get(agent.Descriptor.Id).Failures == 1, cancellationToken: TestContext.Current.CancellationToken);

        var entry = State(harness).Get(agent.Descriptor.Id);
        entry.NextRefreshAt.Should().Be(harness.Time.GetUtcNow() + TimeSpan.FromMinutes(10));
        entry.LastAttempt!.Message!.Text.Should().Be("executable not found");
        entry.LastGood.Should().BeNull();
        (await Snapshots(harness)).Should().BeEmpty();
        (await harness.QueryAsync(new GetUsageLimitsQuery())).Agents.Single().Message!.Text.Should().Be("executable not found");
    }

    [Fact]
    public async Task Manual_refresh_waits_for_the_job_and_is_throttled()
    {
        var agent = FakeAgent.Exclusive();
        agent.UsageLimits.Returns(Good);
        await using var harness = await StartAsync(agent);
        await UntilSnapshotsAsync(harness, 1);
        harness.Time.Advance(TimeSpan.FromSeconds(31));
        agent.UsageLimits.Returns(Good with { Plan = "max" });

        var refreshed = await harness.SendAsync(new RefreshUsageLimitsCommand(null));

        refreshed.Agents.Single().Plan.Should().Be("max");
        agent.UsageLimits.Returns(Good with { Plan = "ultra" });
        (await harness.SendAsync(new RefreshUsageLimitsCommand(agent.Descriptor.Id.Value))).Agents.Single().Plan.Should().Be("max");
    }

    [Fact]
    public async Task Pushed_updates_are_merged_and_persisted()
    {
        var agent = FakeAgent.Exclusive();
        agent.UsageLimits.Returns(UsageLimitReading.Failed(UsageLimitState.Unavailable, TestText.Of("down")));
        agent.UsageLimits.AddUpdate(Good with { Windows = [new UsageLimitWindow("w2", UsageLimitWindowKind.Weekly, null, 50, null, null)] });
        await using var harness = await StartAsync(agent);

        await UntilSnapshotsAsync(harness, 1);

        State(harness).Get(agent.Descriptor.Id).LastGood!.Windows.Select(window => window.Id).Should().Contain("w2");
    }

    [Fact]
    public async Task Usage_limits_reported_by_a_run_are_persisted()
    {
        var agent = FakeAgent.Exclusive();
        agent.UsageLimits.Returns(UsageLimitReading.Failed(UsageLimitState.Unavailable, TestText.Of("down")));
        agent.Sessions.NextSession(new FakeAgentScript().Then(
            new Laneforge.Agents.Models.Events.UsageLimitsReported(Good with { Windows = [new UsageLimitWindow("w3", UsageLimitWindowKind.Session, null, 70, null, null)] })));
        await using var world = await SessionWorld.CreateAsync(agent);

        await world.Harness.SendAsync(new StartSessionCommand(agent.Descriptor.Id.Value, world.Lane.Id, "go", null, null, null, []));

        await UntilSnapshotsAsync(world.Harness, 1);
        State(world.Harness).Get(agent.Descriptor.Id).LastGood!.Windows.Select(window => window.Id).Should().Contain("w3");
    }

    [Fact]
    public async Task Agents_without_usage_limits_are_skipped()
    {
        var limited = FakeAgent.Exclusive();
        limited.UsageLimits.Returns(Good);
        var plain = new FakeAgent(new AgentDescriptor(new AgentId("plain"), "Plain", "plain", "plain", AgentLiveMode.Exclusive, false, false));
        await using var harness = AppHarness.Create().WithFakeAgent(limited).WithFakeAgent(plain).Build();
        await harness.InitializeAsync();

        await UntilSnapshotsAsync(harness, 1);

        (await Snapshots(harness)).Should().ContainSingle().Which.AgentId.Should().Be(limited.Descriptor.Id);
        harness.ClientEvents.Should().NotHavePublished<UsageLimitsUpdatedEvent>(updated => updated.Snapshot.AgentId == "plain");
    }

    private static async Task<AppHarness> StartAsync(FakeAgent agent, TestStore? store = null)
    {
        var builder = AppHarness.Create().WithFakeAgent(agent);
        if (store is not null)
        {
            builder.WithStore(store);
        }

        var harness = builder.Build();
        await harness.InitializeAsync();
        return harness;
    }

    private static UsageLimitsState State(AppHarness harness) => harness.Services.GetRequiredService<UsageLimitsState>();

    private static Task<IReadOnlyList<Laneforge.App.Costs.UsageLimits.Models.UsageLimitSnapshotRecord>> Snapshots(AppHarness harness) =>
        harness.LoadAsync((store, token) => store.UsageLimitSnapshots.ToListAsync(token));

    private static Task UntilSnapshotsAsync(AppHarness harness, int count) =>
        Eventually.UntilAsync(async _ => (await Snapshots(harness)).Count == count, cancellationToken: TestContext.Current.CancellationToken);
}
