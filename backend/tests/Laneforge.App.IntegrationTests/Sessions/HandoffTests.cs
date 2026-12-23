using Laneforge.Agents.Models.Launcher;
using Laneforge.App.IntegrationTests.Sessions.Support;
using Laneforge.App.IntegrationTests.Support;
using Laneforge.App.Sessions.Continue;
using Laneforge.App.Sessions.Exceptions;
using Laneforge.App.Sessions.Send;
using Laneforge.Common.Abstraction.Processes;
using Laneforge.Contracts.Sessions.Models;
using Laneforge.Testing.Agents;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Laneforge.App.IntegrationTests.Sessions;

public sealed class HandoffTests
{
    private readonly ControlledProcessInfo _processes = new();

    [Fact]
    public async Task Shared_agents_are_blocked()
    {
        var agent = FakeAgent.Shared();
        await using var world = await CreateAsync(agent);

        var decision = await ReportAsync(world, AgentLaunchPhase.Running);

        decision.Should().Be(AgentLaunchDecision.Blocked);
    }

    [Fact]
    public async Task Continue_moves_a_terminal_session_into_the_app_and_return_gives_it_back()
    {
        var agent = FakeAgent.Exclusive();
        await using var world = await CreateAsync(agent);
        var session = await world.AddObservedAsync("ext-1", AgentSessionStatusContract.Running);

        (await ReportAsync(world, AgentLaunchPhase.Running)).Should().Be(AgentLaunchDecision.Run);
        var requested = await world.Harness.SendAsync(new ContinueSessionCommand(session.Id, false));
        requested.Kind.Should().Be(AgentSessionKindContract.Observed);
        (await ReportAsync(world, AgentLaunchPhase.Running)).Should().Be(AgentLaunchDecision.Stop);
        _processes.Exited = true;
        (await ReportAsync(world, AgentLaunchPhase.Exited)).Should().Be(AgentLaunchDecision.Moved);
        (await world.Harness.SessionAsync(session.Id)).Kind.Should().Be(AgentSessionKindContract.Managed);

        (await ReportAsync(world, AgentLaunchPhase.Return)).Should().Be(AgentLaunchDecision.Returned);

        var returned = await world.Harness.SessionAsync(session.Id);
        returned.Kind.Should().Be(AgentSessionKindContract.Observed);
        returned.Status.Should().Be(AgentSessionStatusContract.Stopped);
    }

    [Fact]
    public async Task Continue_needs_a_confirmation_while_the_terminal_may_be_open()
    {
        var agent = FakeAgent.Exclusive();
        await using var world = await CreateAsync(agent);
        var session = await world.AddObservedAsync("ext-1");
        session.UpdatedAt = world.Harness.Time.GetUtcNow();
        await world.Harness.CommitAsync(work => work.Store.AgentSessions.Update(session));

        await ((Func<Task>)(() => world.Harness.SendAsync(new ContinueSessionCommand(session.Id, false)))).Should().ThrowAsync<SessionActiveException>();
        var continued = await world.Harness.SendAsync(new ContinueSessionCommand(session.Id, true));

        continued.Kind.Should().Be(AgentSessionKindContract.Managed);
        continued.Status.Should().Be(AgentSessionStatusContract.Resumable);
        await ((Func<Task>)(() => world.Harness.SendAsync(new ContinueSessionCommand(session.Id, true)))).Should().ThrowAsync<SessionAlreadyManagedException>();
        await world.Harness.SendAsync(new SendMessageCommand(session.Id, "next", []));
        agent.Sessions.Resumed.Should().Equal("ext-1");
    }

    [Fact]
    public async Task Continue_never_takes_a_session_held_by_its_agent()
    {
        var agent = FakeAgent.Exclusive();
        agent.LiveSessions.Held("ext-1");
        await using var world = await CreateAsync(agent);
        var session = await world.AddObservedAsync("ext-1");

        await ((Func<Task>)(() => world.Harness.SendAsync(new ContinueSessionCommand(session.Id, true)))).Should().ThrowAsync<SessionActiveException>();
    }

    [Fact]
    public async Task Shared_session_continues_without_a_confirmation()
    {
        var agent = FakeAgent.Shared();
        await using var world = await CreateAsync(agent);
        var session = await world.AddObservedAsync("ext-1");
        session.UpdatedAt = world.Harness.Time.GetUtcNow();
        await world.Harness.CommitAsync(work => work.Store.AgentSessions.Update(session));

        (await world.Harness.SendAsync(new ContinueSessionCommand(session.Id, false))).Kind.Should().Be(AgentSessionKindContract.Managed);
    }

    [Fact]
    public async Task Unknown_launch_is_blocked()
    {
        var agent = FakeAgent.Exclusive();
        await using var world = await CreateAsync(agent);

        var decision = await ReportAsync(world, AgentLaunchPhase.Exited);

        decision.Should().Be(AgentLaunchDecision.Blocked);
    }

    private static readonly Guid LaunchId = Guid.Parse("11111111-1111-1111-1111-111111111111");

    private Task<SessionWorld> CreateAsync(FakeAgent agent) =>
        SessionWorld.CreateAsync(agent, builder => builder.WithServices(services =>
        {
            services.RemoveAll<IProcessInfo>();
            services.AddSingleton<IProcessInfo>(_processes);
        }));

    private static Task<AgentLaunchDecision> ReportAsync(SessionWorld world, AgentLaunchPhase phase) =>
        world.Harness.Live.ReportLauncherAsync(new AgentLaunchReport(world.Agent.Descriptor.Id, "ext-1", LaunchId, 4242, phase), TestContext.Current.CancellationToken);
}
