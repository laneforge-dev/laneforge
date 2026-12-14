using Laneforge.Agents.Models.Launcher;
using Laneforge.App.IntegrationTests.Sessions.Support;
using Laneforge.App.IntegrationTests.Support;
using Laneforge.App.Sessions.Continue;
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
