using Laneforge.Agents.Exceptions;
using Laneforge.Agents.Models.Events;
using Laneforge.Agents.Models.Installation;
using Laneforge.App.IntegrationTests.Sessions.Support;
using Laneforge.App.IntegrationTests.Support;
using Laneforge.App.Sessions.Exceptions;
using Laneforge.App.Sessions.Start;
using Laneforge.Contracts.Events;
using Laneforge.Contracts.Sessions.Models;
using Laneforge.Testing.Agents;
using Laneforge.Testing.Assertions;
using Laneforge.Testing.Async;
using Laneforge.Testing.Texts;

namespace Laneforge.App.IntegrationTests.Sessions;

public sealed class StartSessionTests
{
    [Fact]
    public async Task Start_creates_a_live_run_and_sends_the_prompt()
    {
        var agent = FakeAgent.Exclusive();
        agent.Sessions.NextSession(new FakeAgentScript().Then(AgentEvents.Text("Hello"), AgentEvents.Status(AgentStatus.Idle)));
        await using var world = await SessionWorld.CreateAsync(agent);

        var started = await world.Harness.SendAsync(Start(world, agent, "Fix the bug"));

        started.LaneId.Should().Be(world.Lane.Id);
        started.Title.Should().Be("Fix the bug");
        agent.Sessions.Created.Should().ContainSingle().Which.Sent.Should().ContainSingle().Which.Text.Should().Be("Fix the bug");
        await Eventually.UntilAsync(async _ => (await world.Harness.SessionAsync(started.Id)).Status == AgentSessionStatusContract.Idle, cancellationToken: TestContext.Current.CancellationToken);
        var events = await world.Harness.EventsAsync(started.Id);
        events.Select(row => row.Kind).Should().ContainInOrder("prompt", "text");
        world.Harness.ClientEvents.Should().HavePublished<AgentEventAdded>(added => added.SessionId == started.Id && added.LaneId == world.Lane.Id);
    }

    [Fact]
    public async Task Start_on_the_main_lane_is_rejected()
    {
        await using var world = await SessionWorld.CreateAsync(FakeAgent.Exclusive());

        var act = () => world.Harness.SendAsync(Start(world, world.Agent, "hi", world.MainLane.Id));

        (await act.Should().ThrowAsync<LaneReadOnlyException>()).Which.ErrorCode.Should().Be("Lane.ReadOnly");
    }

    [Fact]
    public async Task Second_start_on_a_busy_lane_is_rejected()
    {
        await using var world = await SessionWorld.CreateAsync(FakeAgent.Exclusive());
        await world.Harness.SendAsync(Start(world, world.Agent, "first"));

        var act = () => world.Harness.SendAsync(Start(world, world.Agent, "second"));

        (await act.Should().ThrowAsync<LaneforgeException>()).Which.ErrorCode.Should().Be("Lane.Busy");
    }

    [Fact]
    public async Task Start_with_an_agent_that_is_not_ready_is_rejected()
    {
        var agent = FakeAgent.Exclusive();
        agent.Installation.Returns(new AgentReadiness(agent.Id(), AgentReadinessState.NotReady, AgentReadinessStep.Executable, TestText.Of("Missing."), null, null, null, [], DateTimeOffset.UnixEpoch));
        await using var world = await SessionWorld.CreateAsync(agent);

        var act = () => world.Harness.SendAsync(Start(world, agent, "hi"));

        await act.Should().ThrowAsync<AgentUnavailableException>();
    }

    private static StartSessionCommand Start(SessionWorld world, FakeAgent agent, string prompt, Guid? laneId = null) =>
        new(agent.Descriptor.Id.Value, laneId ?? world.Lane.Id, prompt, null, null, null, []);
}
