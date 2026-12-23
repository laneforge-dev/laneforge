using Laneforge.Agents.Exceptions;
using Laneforge.Agents.Models.Events;
using Laneforge.App.IntegrationTests.Sessions.Support;
using Laneforge.App.Sessions.Send;
using Laneforge.Contracts.Sessions.Models;
using Laneforge.Testing.Agents;

namespace Laneforge.App.IntegrationTests.Sessions;

public sealed class SessionFailureTests
{
    [Fact]
    public async Task Failed_start_is_visible_and_frees_the_lane()
    {
        var agent = FakeAgent.Exclusive();
        agent.Sessions.FailNext(new InvalidOperationException("no executable"));
        await using var world = await SessionWorld.CreateAsync(agent);

        await ((Func<Task>)(() => world.StartAsync("one"))).Should().ThrowAsync<InvalidOperationException>();

        var failed = await world.OnlySessionAsync();
        failed.Status.Should().Be(AgentSessionStatusContract.Failed);
        (await world.Harness.EventsAsync(failed.Id)).Select(row => row.Kind).Should().Equal("error", "status");
        (await world.StartAsync("two")).IsLive.Should().BeTrue();
    }

    [Fact]
    public async Task Cancelled_start_ends_stopped()
    {
        var agent = FakeAgent.Exclusive();
        agent.Sessions.FailNext(new OperationCanceledException());
        await using var world = await SessionWorld.CreateAsync(agent);

        await ((Func<Task>)(() => world.StartAsync("one"))).Should().ThrowAsync<OperationCanceledException>();

        (await world.OnlySessionAsync()).Status.Should().Be(AgentSessionStatusContract.Stopped);
        (await world.StartAsync("two")).IsLive.Should().BeTrue();
    }

    [Fact]
    public async Task First_message_that_cannot_be_sent_fails_the_session()
    {
        var agent = FakeAgent.Exclusive();
        agent.Sessions.NextSession(new FakeAgentSession("ext-1").FailNextSend(new IOException("broken pipe")));
        await using var world = await SessionWorld.CreateAsync(agent);

        await ((Func<Task>)(() => world.StartAsync("one"))).Should().ThrowAsync<AgentSendFailedException>();

        (await world.OnlySessionAsync()).Status.Should().Be(AgentSessionStatusContract.Failed);
        agent.Sessions.Created[0].Stopped.Should().BeTrue();
        (await world.StartAsync("two")).IsLive.Should().BeTrue();
    }

    [Fact]
    public async Task Later_message_that_cannot_be_sent_keeps_the_session_usable()
    {
        var agent = FakeAgent.Exclusive();
        var live = new FakeAgentSession("ext-1", new FakeAgentScript().Then(AgentEvents.Status(AgentStatus.Idle)));
        agent.Sessions.NextSession(live);
        await using var world = await SessionWorld.CreateAsync(agent);
        var session = await world.StartAsync("one");
        await world.UntilStatusAsync(session.Id, AgentSessionStatusContract.Idle);
        live.FailNextSend(new IOException("broken pipe"));

        await ((Func<Task>)(() => world.Harness.SendAsync(new SendMessageCommand(session.Id, "two", [])))).Should().ThrowAsync<AgentSendFailedException>();

        (await world.Harness.SessionAsync(session.Id)).Status.Should().Be(AgentSessionStatusContract.Idle);
        var sent = await world.Harness.SendAsync(new SendMessageCommand(session.Id, "three", []));
        sent.IsLive.Should().BeTrue();
        live.Sent.Select(prompt => prompt.Text).Should().Equal("one", "two", "three");
    }

    [Fact]
    public async Task Failed_turn_fails_the_session_and_keeps_it_usable()
    {
        var agent = FakeAgent.Exclusive();
        var live = new FakeAgentSession("ext-1", new FakeAgentScript().Then(
            AgentEvents.Text("partial"),
            new ErrorRaised(Detail: "offline"),
            AgentEvents.Status(AgentStatus.Idle),
            AgentEvents.Status(AgentStatus.Failed)));
        agent.Sessions.NextSession(live);
        await using var world = await SessionWorld.CreateAsync(agent);
        var session = await world.StartAsync("one");

        await world.UntilStatusAsync(session.Id, AgentSessionStatusContract.Failed);
        (await world.Harness.SessionAsync(session.Id)).LastResponseSequence.Should().NotBeNull();

        (await world.Harness.SendAsync(new SendMessageCommand(session.Id, "two", []))).IsLive.Should().BeTrue();
        live.Sent.Select(prompt => prompt.Text).Should().Equal("one", "two");
    }

    [Fact]
    public async Task Crashed_agent_fails_the_session_and_frees_the_lane()
    {
        var agent = FakeAgent.Exclusive();
        await using var world = await SessionWorld.CreateAsync(agent);
        var session = await world.StartAsync("one");

        agent.Sessions.Created[0].Complete(AgentStatus.Failed);

        await world.UntilStatusAsync(session.Id, AgentSessionStatusContract.Failed);
        await world.UntilAsync(async () =>
        {
            try
            {
                return (await world.StartAsync("two")).IsLive;
            }
            catch (LaneforgeException)
            {
                return false;
            }
        });
    }
}
