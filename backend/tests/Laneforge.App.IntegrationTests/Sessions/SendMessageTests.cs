using Laneforge.Agents.Models.Events;
using Laneforge.Agents.Models.Hooks;
using Laneforge.App.IntegrationTests.Sessions.Support;
using Laneforge.App.IntegrationTests.Support;
using Laneforge.App.Live.CancelQueuedMessage;
using Laneforge.App.Live.Models;
using Laneforge.App.Persistence;
using Laneforge.App.Sessions.Exceptions;
using Laneforge.App.Sessions.Send;
using Laneforge.App.Sessions.Start;
using Laneforge.Contracts.Sessions.Models;
using Laneforge.Testing.Agents;
using Laneforge.Testing.Async;

namespace Laneforge.App.IntegrationTests.Sessions;

public sealed class SendMessageTests
{
    [Fact]
    public async Task Send_to_a_live_managed_session_reuses_the_run()
    {
        var agent = FakeAgent.Exclusive();
        agent.Sessions.NextSession(new FakeAgentScript().Then(AgentEvents.Status(AgentStatus.Idle)).Then(AgentEvents.Status(AgentStatus.Idle)));
        await using var world = await SessionWorld.CreateAsync(agent);
        var started = await world.Harness.SendAsync(new StartSessionCommand(agent.Id().Value, world.Lane.Id, "one", null, null, null, []));
        await Eventually.UntilAsync(async _ => (await world.Harness.SessionAsync(started.Id)).Status == AgentSessionStatusContract.Idle, cancellationToken: TestContext.Current.CancellationToken);

        await world.Harness.SendAsync(new SendMessageCommand(started.Id, "two", []));

        agent.Sessions.Created.Should().ContainSingle().Which.Sent.Select(prompt => prompt.Text).Should().Equal("one", "two");
    }

    [Fact]
    public async Task Observed_exclusive_session_without_a_connected_terminal_is_rejected()
    {
        await using var world = await SessionWorld.CreateAsync(FakeAgent.Exclusive());
        var session = await world.AddObservedAsync("ext-1");

        var act = () => world.Harness.SendAsync(new SendMessageCommand(session.Id, "hi", []));

        await act.Should().ThrowAsync<LaneforgeException>();
    }

    [Fact]
    public async Task Observed_exclusive_session_queues_the_message_and_the_stop_hook_takes_it()
    {
        var agent = FakeAgent.Exclusive();
        await using var world = await SessionWorld.CreateAsync(agent);
        var session = await world.AddObservedAsync("ext-1");
        (await world.Harness.HookAsync(agent, AgentHookKind.SessionStart, new SessionStartedHookRequest("ext-1", null, ReadOnlyMemory<byte>.Empty))).Body?.Dispose();

        var changed = await world.Harness.SendAsync(new SendMessageCommand(session.Id, "follow up", []));

        changed.QueuedMessages.Should().ContainSingle().Which.Text.Should().Be("follow up");
        var reply = await world.Harness.HookAsync(agent, AgentHookKind.Stop, new TurnStoppedHookRequest("ext-1", null, false, ReadOnlyMemory<byte>.Empty));
        reply.Body?.Dispose();
        reply.Status.Should().Be(App.Abstraction.Live.HookReplyStatus.Answered);
        agent.Hooks.Formatted.OfType<ContinueHookResult>().Should().ContainSingle().Which.Prompt.Should().Contain("follow up");
        var rows = await world.Harness.LoadAsync((store, token) => store.LiveMessages.Where(row => row.SessionId == session.Id).ToListAsync(token));
        rows.Should().ContainSingle().Which.State.Should().Be(LiveMessageState.Delivered);
    }

    [Fact]
    public async Task Cancel_removes_a_queued_message()
    {
        var agent = FakeAgent.Exclusive();
        await using var world = await SessionWorld.CreateAsync(agent);
        var session = await world.AddObservedAsync("ext-1");
        (await world.Harness.HookAsync(agent, AgentHookKind.SessionStart, new SessionStartedHookRequest("ext-1", null, ReadOnlyMemory<byte>.Empty))).Body?.Dispose();

        var changed = await world.Harness.SendAsync(new SendMessageCommand(session.Id, "follow up", []));
        var cancelled = await world.Harness.SendAsync(new CancelQueuedMessageCommand(session.Id, changed.QueuedMessages[0].Id));

        cancelled.QueuedMessages.Should().BeEmpty();
    }

    [Fact]
    public async Task Observed_shared_session_delivers_through_the_agent()
    {
        var agent = FakeAgent.Shared();
        await using var world = await SessionWorld.CreateAsync(agent);
        var session = await world.AddObservedAsync("ext-1");

        await world.Harness.SendAsync(new SendMessageCommand(session.Id, "hello", []));

        agent.LiveSessions.Delivered.Should().ContainSingle().Which.Text.Should().Be("hello");
    }

    [Fact]
    public async Task Stopped_managed_session_without_external_id_is_not_resumable()
    {
        await using var world = await SessionWorld.CreateAsync(FakeAgent.Exclusive());
        var session = Seed.Session(world.Repository.Id, world.Lane.Id);
        session.AgentId = world.Agent.Id();
        session.Status = AgentSessionStatusContract.Stopped;
        await world.Harness.CommitAsync(work => work.Store.AgentSessions.Add(session));

        var act = () => world.Harness.SendAsync(new SendMessageCommand(session.Id, "hi", []));

        await act.Should().ThrowAsync<SessionNotResumableException>();
    }
}
