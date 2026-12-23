using Laneforge.Agents.Models.Events;
using Laneforge.App.IntegrationTests.Sessions.Support;
using Laneforge.App.Sessions.Send;
using Laneforge.App.Sessions.Start;
using Laneforge.Contracts.Sessions.Models;
using Laneforge.Testing.Agents;

namespace Laneforge.App.IntegrationTests.Sessions;

public sealed class SessionRunPurposeTests
{
    [Fact]
    public async Task Start_with_a_purpose_persists_it_while_the_agent_works()
    {
        var agent = FakeAgent.Exclusive();
        await using var world = await SessionWorld.CreateAsync(agent);

        var started = await world.Harness.SendAsync(
            new StartSessionCommand(agent.Id().Value, world.Lane.Id, "Resolve", null, [], Purpose: AgentRunPurposeContract.ResolveConflicts));

        started.RunPurpose.Should().Be(AgentRunPurposeContract.ResolveConflicts);
        (await world.OnlySessionAsync()).RunPurpose.Should().Be(AgentRunPurposeContract.ResolveConflicts);
        (await world.Harness.SessionAsync(started.Id)).RunPurpose.Should().Be(AgentRunPurposeContract.ResolveConflicts);
    }

    [Fact]
    public async Task The_purpose_is_cleared_when_the_run_ends()
    {
        var agent = FakeAgent.Exclusive();
        agent.Sessions.NextSession(new FakeAgentScript().Then(AgentEvents.Status(AgentStatus.Idle)));
        await using var world = await SessionWorld.CreateAsync(agent);

        var started = await world.Harness.SendAsync(
            new StartSessionCommand(agent.Id().Value, world.Lane.Id, "Merge main", null, [], Purpose: AgentRunPurposeContract.UpdateFromBase));
        await world.UntilStatusAsync(started.Id, AgentSessionStatusContract.Idle);

        (await world.Harness.SessionAsync(started.Id)).RunPurpose.Should().BeNull();
        (await world.OnlySessionAsync()).RunPurpose.Should().BeNull();
    }

    [Fact]
    public async Task Sending_with_a_purpose_records_it_for_the_next_run()
    {
        var agent = FakeAgent.Exclusive();
        agent.Sessions.NextSession(new FakeAgentScript().Then(AgentEvents.Status(AgentStatus.Idle)));
        await using var world = await SessionWorld.CreateAsync(agent);
        var session = await world.StartAsync("one");
        await world.UntilStatusAsync(session.Id, AgentSessionStatusContract.Idle);

        var sent = await world.Harness.SendAsync(new SendMessageCommand(session.Id, "Check overlaps", [], AgentRunPurposeContract.CheckOverlaps));

        sent.RunPurpose.Should().Be(AgentRunPurposeContract.CheckOverlaps);
        (await world.OnlySessionAsync()).RunPurpose.Should().Be(AgentRunPurposeContract.CheckOverlaps);
    }

    [Fact]
    public async Task Sending_without_a_purpose_clears_an_earlier_one()
    {
        var agent = FakeAgent.Exclusive();
        await using var world = await SessionWorld.CreateAsync(agent);
        var started = await world.Harness.SendAsync(
            new StartSessionCommand(agent.Id().Value, world.Lane.Id, "Resolve", null, [], Purpose: AgentRunPurposeContract.ResolveConflicts));

        var sent = await world.Harness.SendAsync(new SendMessageCommand(started.Id, "Something else", []));

        sent.RunPurpose.Should().BeNull();
    }
}
