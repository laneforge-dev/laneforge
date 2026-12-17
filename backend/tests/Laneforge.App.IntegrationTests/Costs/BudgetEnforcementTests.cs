using Laneforge.Agents.Models.Events;
using Laneforge.Agents.Models.Launcher;
using Laneforge.App.Costs.Budgets.Models;
using Laneforge.App.IntegrationTests.Costs.Support;
using Laneforge.App.IntegrationTests.Sessions.Support;
using Laneforge.App.IntegrationTests.Support;
using Laneforge.App.Sessions.Continue;
using Laneforge.App.Sessions.Send;
using Laneforge.App.Sessions.Start;
using Laneforge.Common.Abstraction.Processes;
using Laneforge.Contracts.Common;
using Laneforge.Contracts.Costs.Models;
using Laneforge.Contracts.Events;
using Laneforge.Contracts.Sessions.Models;
using Laneforge.Testing.Agents;
using Laneforge.Testing.Assertions;
using Laneforge.Testing.Async;
using Laneforge.Testing.Events;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Laneforge.App.IntegrationTests.Costs;

public sealed class BudgetEnforcementTests
{
    private static readonly Guid LaunchId = Guid.Parse("22222222-2222-2222-2222-222222222222");

    private readonly ControlledProcessInfo _processes = new();

    [Theory]
    [InlineData(BudgetLimitActionContract.Block)]
    [InlineData(BudgetLimitActionContract.Stop)]
    public async Task Over_period_rejects_start_send_and_continue(BudgetLimitActionContract action)
    {
        await using var world = await CreateAsync(FakeAgent.Exclusive());
        var session = await world.AddObservedAsync("ext-1");
        await world.Harness.UseBudgetsAsync(new BudgetSettings { DailyUsd = 1, DailyAtLimit = action });
        world.Harness.Spend(2);

        await ExpectBudgetExceededAsync(() => world.Harness.SendAsync(Start(world)));
        await ExpectBudgetExceededAsync(() => world.Harness.SendAsync(new SendMessageCommand(session.Id, "more", [])));
        await ExpectBudgetExceededAsync(() => world.Harness.SendAsync(new ContinueSessionCommand(session.Id, false)));
    }

    [Fact]
    public async Task Over_period_blocks_a_terminal_takeover()
    {
        await using var world = await CreateAsync(FakeAgent.Exclusive());
        var session = await world.AddObservedAsync("ext-1", AgentSessionStatusContract.Running);
        await world.Harness.UseBudgetsAsync(new BudgetSettings { DailyUsd = 1 });
        (await ReportAsync(world, AgentLaunchPhase.Running)).Should().Be(AgentLaunchDecision.Run);
        await world.Harness.SendAsync(new ContinueSessionCommand(session.Id, false));
        world.Harness.Spend(2);
        _processes.Exited = true;

        (await ReportAsync(world, AgentLaunchPhase.Exited)).Should().Be(AgentLaunchDecision.Blocked);
    }

    [Fact]
    public async Task Over_period_with_warn_allows_new_work()
    {
        await using var world = await CreateAsync(FakeAgent.Exclusive());
        await world.Harness.UseBudgetsAsync(new BudgetSettings { DailyUsd = 1, DailyAtLimit = BudgetLimitActionContract.Warn });
        world.Harness.Spend(2);

        var started = await world.Harness.SendAsync(Start(world));

        started.LaneId.Should().Be(world.Lane.Id);
    }

    [Fact]
    public async Task Per_agent_block_rejects_that_run_but_allows_a_new_start()
    {
        await using var world = await CreateAsync(FakeAgent.Exclusive());
        var session = await world.AddObservedAsync("ext-1");
        session.TotalCostUsd = 6;
        await world.Harness.CommitAsync(work => work.Store.AgentSessions.Update(session));
        await world.Harness.UseBudgetsAsync(new BudgetSettings { PerAgentUsd = 5, PerAgentAtLimit = BudgetLimitActionContract.Block });

        await ExpectBudgetExceededAsync(() => world.Harness.SendAsync(new SendMessageCommand(session.Id, "more", [])));
        await ExpectBudgetExceededAsync(() => world.Harness.SendAsync(new ContinueSessionCommand(session.Id, false)));
        (await world.Harness.SendAsync(Start(world))).LaneId.Should().Be(world.Lane.Id);
    }

    [Fact]
    public async Task Per_agent_block_blocks_the_takeover_of_that_run()
    {
        await using var world = await CreateAsync(FakeAgent.Exclusive());
        var session = await world.AddObservedAsync("ext-1", AgentSessionStatusContract.Running);
        await world.Harness.UseBudgetsAsync(new BudgetSettings { PerAgentUsd = 5, PerAgentAtLimit = BudgetLimitActionContract.Block });
        (await ReportAsync(world, AgentLaunchPhase.Running)).Should().Be(AgentLaunchDecision.Run);
        await world.Harness.SendAsync(new ContinueSessionCommand(session.Id, false));
        var stored = await world.Harness.SessionAsync(session.Id);
        stored.TotalCostUsd = 6;
        await world.Harness.CommitAsync(work => work.Store.AgentSessions.Update(stored));
        _processes.Exited = true;

        (await ReportAsync(world, AgentLaunchPhase.Exited)).Should().Be(AgentLaunchDecision.Blocked);
    }

    [Fact]
    public async Task Per_agent_stop_stops_the_run()
    {
        var agent = FakeAgent.Exclusive();
        agent.Sessions.NextSession(new FakeAgentScript().Then(AgentEvents.Usage("claude-sonnet-4-6", 1000, 100, 2)));
        await using var world = await CreateAsync(agent);
        await world.Harness.UseBudgetsAsync(new BudgetSettings { PerAgentUsd = 1 });

        var started = await world.Harness.SendAsync(Start(world));

        await UntilStoppedAsync(world, agent.Sessions.Created[0]);
        var events = await world.Harness.EventsAsync(started.Id);
        events.Should().Contain(row => row.Kind == "error" && row.Payload.Contains(ErrorCodes.BudgetExceeded) && row.Payload.Contains("\"limitUsd\":\"1\"") && !row.Payload.Contains("reached its budget"));
        world.Harness.ClientEvents.Should().HavePublished<BudgetReachedEvent>(reached => reached.SessionId == started.Id && reached.Period == null)
            .Should().ContainSingle();
    }

    [Fact]
    public async Task Period_stop_stops_every_running_run()
    {
        var agent = FakeAgent.Shared();
        agent.Sessions.NextSession(new FakeAgentScript().Then(AgentEvents.Status(AgentStatus.Idle)));
        agent.Sessions.NextSession(new FakeAgentScript().Then(AgentEvents.Usage("claude-sonnet-4-6", 1000, 100, 2)));
        await using var world = await CreateAsync(agent);
        var second = Seed.Lane(world.Repository.Id, "second");
        await world.Harness.CommitAsync(work => work.Store.Lanes.Add(second));
        await world.Harness.UseBudgetsAsync(new BudgetSettings { DailyUsd = 1, DailyAtLimit = BudgetLimitActionContract.Stop });

        await world.Harness.SendAsync(Start(world));
        await Eventually.UntilAsync(() => agent.Sessions.Created.Count == 1, cancellationToken: TestContext.Current.CancellationToken);
        await world.Harness.SendAsync(Start(world, second.Id));

        await UntilStoppedAsync(world, agent.Sessions.Created[0]);
        await UntilStoppedAsync(world, agent.Sessions.Created[1]);
    }

    [Fact]
    public async Task Budget_reached_is_published_once_per_crossing()
    {
        var agent = FakeAgent.Exclusive();
        agent.Sessions.NextSession(new FakeAgentScript().Then(
            AgentEvents.Usage("claude-sonnet-4-6", 1000, 100, 2),
            AgentEvents.Usage("claude-sonnet-4-6", 1000, 100, 1),
            AgentEvents.Status(AgentStatus.Idle)));
        await using var world = await CreateAsync(agent);
        await world.Harness.UseBudgetsAsync(new BudgetSettings { DailyUsd = 1, DailyAtLimit = BudgetLimitActionContract.Warn });

        var started = await world.Harness.SendAsync(Start(world));
        await Eventually.UntilAsync(async _ => (await world.Harness.SessionAsync(started.Id)).Status == AgentSessionStatusContract.Idle, cancellationToken: TestContext.Current.CancellationToken);

        await Eventually.UntilAsync(
            () => world.Harness.ClientEvents.Published<BudgetReachedEvent>().Any(),
            cancellationToken: TestContext.Current.CancellationToken);
        world.Harness.ClientEvents.Should().HavePublished<BudgetReachedEvent>(reached => reached.State == BudgetStateContract.Over)
            .Should().ContainSingle().Which.Period.Should().Be(BudgetPeriodContract.Day);
    }

    private Task<SessionWorld> CreateAsync(FakeAgent agent) =>
        SessionWorld.CreateAsync(agent, builder => builder.WithServices(services =>
        {
            services.RemoveAll<IProcessInfo>();
            services.AddSingleton<IProcessInfo>(_processes);
        }));

    private static StartSessionCommand Start(SessionWorld world, Guid? laneId = null) =>
        new(world.Agent.Descriptor.Id.Value, laneId ?? world.Lane.Id, "go", null, null, null, []);

    private static async Task ExpectBudgetExceededAsync(Func<Task> act) =>
        (await act.Should().ThrowAsync<LaneforgeException>()).Which.ErrorCode.Should().Be(ErrorCodes.BudgetExceeded);

    private static Task<AgentLaunchDecision> ReportAsync(SessionWorld world, AgentLaunchPhase phase) =>
        world.Harness.Live.ReportLauncherAsync(new AgentLaunchReport(world.Agent.Descriptor.Id, "ext-1", LaunchId, 4242, phase), TestContext.Current.CancellationToken);

    private static Task UntilStoppedAsync(SessionWorld world, FakeAgentSession session) =>
        Eventually.UntilAsync(() =>
        {
            if (!session.Stopped)
            {
                world.Harness.Time.Advance(TimeSpan.FromSeconds(1));
            }

            return session.Stopped;
        }, cancellationToken: TestContext.Current.CancellationToken);
}
