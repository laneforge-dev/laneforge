using System.Text;
using Laneforge.Agents.Models.Events;
using Laneforge.Agents.Models.Identity;
using Laneforge.Agents.Models.Sessions;
using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Attachments;
using Laneforge.App.IntegrationTests.Sessions.Support;
using Laneforge.App.IntegrationTests.Support;
using Laneforge.App.Persistence;
using Laneforge.App.Sessions.Archive;
using Laneforge.App.Sessions.ChangeMode;
using Laneforge.App.Sessions.Clear;
using Laneforge.App.Sessions.Exceptions;
using Laneforge.App.Sessions.Interrupt;
using Laneforge.App.Sessions.MarkRead;
using Laneforge.App.Sessions.PendingInputs.List;
using Laneforge.App.Sessions.Send;
using Laneforge.App.Sessions.Start;
using Laneforge.App.Sessions.Stop;
using Laneforge.App.Sessions.Unarchive;
using Laneforge.Contracts.Sessions.Models;
using Laneforge.Testing.Agents;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.App.IntegrationTests.Sessions;

public sealed class SessionCommandTests
{
    [Fact]
    public async Task Stop_ends_the_run_and_frees_the_lane()
    {
        var agent = FakeAgent.Exclusive();
        await using var world = await SessionWorld.CreateAsync(agent);
        var session = await world.StartAsync("one");

        var stopped = await world.Harness.SendAsync(new StopSessionCommand(session.Id));

        stopped.Status.Should().Be(AgentSessionStatusContract.Stopped);
        stopped.IsLive.Should().BeFalse();
        agent.Sessions.Created[0].Stopped.Should().BeTrue();
        (await world.StartAsync("two")).IsLive.Should().BeTrue();
    }

    [Theory]
    [InlineData(AgentSessionStatusContract.Resumable, AgentSessionStatusContract.Stopped)]
    [InlineData(AgentSessionStatusContract.Failed, AgentSessionStatusContract.Failed)]
    public async Task Stop_without_a_process_only_ends_open_states(AgentSessionStatusContract status, AgentSessionStatusContract expected)
    {
        await using var world = await SessionWorld.CreateAsync(FakeAgent.Exclusive());
        var session = await world.AddManagedAsync("ext-1", status);

        (await world.Harness.SendAsync(new StopSessionCommand(session.Id))).Status.Should().Be(expected);
    }

    [Fact]
    public async Task Terminal_sessions_cannot_be_controlled()
    {
        await using var world = await SessionWorld.CreateAsync(FakeAgent.Exclusive());
        var session = await world.AddObservedAsync("ext-1");

        await ((Func<Task>)(() => world.Harness.SendAsync(new StopSessionCommand(session.Id)))).Should().ThrowAsync<SessionNotManagedException>();
        await ((Func<Task>)(() => world.Harness.SendAsync(new InterruptSessionCommand(session.Id)))).Should().ThrowAsync<SessionNotManagedException>();
        await ((Func<Task>)(() => world.Harness.SendAsync(new ClearSessionCommand(session.Id)))).Should().ThrowAsync<SessionNotManagedException>();
        await ((Func<Task>)(() => world.Harness.SendAsync(new ChangeSessionModeCommand(session.Id, AgentModes.Default)))).Should().ThrowAsync<SessionNotManagedException>();
    }

    [Fact]
    public async Task Interrupt_cancels_open_requests_and_keeps_the_run()
    {
        var agent = FakeAgent.Exclusive();
        agent.Sessions.NextSession(new FakeAgentScript().Then(AgentEvents.Approval("r1", "Bash")));
        await using var world = await SessionWorld.CreateAsync(agent);
        var session = await world.StartAsync("one");
        await world.UntilAsync(async () => (await world.Harness.QueryAsync(new GetPendingInputsQuery(PendingInputStateContract.Open, null, 10))).Count == 1);

        var interrupted = await world.Harness.SendAsync(new InterruptSessionCommand(session.Id));

        interrupted.IsLive.Should().BeTrue();
        agent.Sessions.Created[0].Interrupted.Should().BeTrue();
        (await world.Harness.QueryAsync(new GetPendingInputsQuery(PendingInputStateContract.Open, null, 10))).Should().BeEmpty();
        (await world.Harness.EventsAsync(session.Id)).Select(row => row.Kind).Should().Contain("interrupted");
    }

    [Fact]
    public async Task Clear_starts_the_next_message_in_a_new_agent_session()
    {
        var agent = FakeAgent.Exclusive();
        agent.Sessions.NextSession(new FakeAgentScript().Then(AgentEvents.Text("hi"), AgentEvents.Status(AgentStatus.Idle)));
        await using var world = await SessionWorld.CreateAsync(agent);
        var session = await world.StartAsync("one");
        await world.UntilStatusAsync(session.Id, AgentSessionStatusContract.Idle);

        var cleared = await world.Harness.SendAsync(new ClearSessionCommand(session.Id));

        cleared.Status.Should().Be(AgentSessionStatusContract.Idle);
        cleared.IsLive.Should().BeFalse();
        (await world.Harness.SessionAsync(session.Id)).ExternalSessionId.Should().BeNull();
        await world.Harness.SendAsync(new SendMessageCommand(session.Id, "two", []));
        agent.Sessions.Resumed.Should().Equal(null, null);
        (await world.Harness.EventsAsync(session.Id)).Select(row => row.Kind).Should().ContainInOrder("prompt", "text", "cleared", "prompt");
    }

    [Fact]
    public async Task Clear_keeps_the_earlier_cost_in_the_total_without_counting_it_again_after_a_resume()
    {
        var agent = FakeAgent.Exclusive();
        agent.Sessions.NextSession(CostTurn(0.015, 0.015));
        agent.Sessions.NextSession(CostTurn(0.02, 0.02));
        agent.Sessions.NextSession(CostTurn(0.01, 0.03));
        await using var world = await SessionWorld.CreateAsync(agent);
        var session = await world.StartAsync("one");
        await world.UntilStatusAsync(session.Id, AgentSessionStatusContract.Idle);

        await world.Harness.SendAsync(new ClearSessionCommand(session.Id));
        await world.Harness.SendAsync(new SendMessageCommand(session.Id, "two", []));
        await UntilTotalAsync(world, session.Id, 0.035);
        await world.Harness.SendAsync(new StopSessionCommand(session.Id));
        await world.Harness.SendAsync(new SendMessageCommand(session.Id, "three", []));
        await UntilTotalAsync(world, session.Id, 0.045);

        agent.Sessions.Options[1].ResumedTotalCostUsd.Should().BeNull();
        agent.Sessions.Options[2].ResumedTotalCostUsd.Should().BeApproximately(0.02, 1e-9);
        var booked = await world.Harness.LoadAsync((store, token) => store.CostRecords.Where(cost => cost.SessionId == session.Id).ToListAsync(token));
        booked.Sum(cost => cost.CostUsd).Should().BeApproximately(0.045, 1e-9);
    }

    [Fact]
    public async Task Changing_the_mode_of_an_idle_session_restarts_it_with_the_next_message()
    {
        var agent = FakeAgent.Exclusive();
        agent.Sessions.NextSession(new FakeAgentScript().Then(AgentEvents.Status(AgentStatus.Idle)));
        await using var world = await SessionWorld.CreateAsync(agent);
        var session = await world.StartAsync("one");
        await world.UntilStatusAsync(session.Id, AgentSessionStatusContract.Idle);

        var changed = await world.Harness.SendAsync(new ChangeSessionModeCommand(session.Id, AgentModes.Default));
        await world.Harness.SendAsync(new SendMessageCommand(session.Id, "two", []));

        changed.Mode.Should().Be(AgentModes.Default);
        changed.IsLive.Should().BeFalse();
        agent.Sessions.Options.Select(options => options.Mode).Should().Equal(AgentModes.AcceptEdits, AgentModes.Default);
        agent.Sessions.Resumed[1].Should().Be(agent.Sessions.Created[0].ExternalSessionId);
    }

    [Fact]
    public async Task Changing_the_mode_keeps_the_old_mode_when_the_agent_cannot_be_stopped()
    {
        var agent = FakeAgent.Exclusive();
        agent.Sessions.NextSession(new FakeAgentScript().Then(AgentEvents.Status(AgentStatus.Idle)));
        await using var world = await SessionWorld.CreateAsync(agent);
        var session = await world.StartAsync("one");
        await world.UntilStatusAsync(session.Id, AgentSessionStatusContract.Idle);
        agent.Sessions.Created[0].FailNextStop(new InvalidOperationException("stop failed"));

        var change = () => world.Harness.SendAsync(new ChangeSessionModeCommand(session.Id, AgentModes.Default));

        await change.Should().ThrowAsync<InvalidOperationException>();
        (await world.Harness.SessionAsync(session.Id)).Mode.Should().Be(AgentModes.AcceptEdits);
    }

    [Fact]
    public async Task Changing_the_mode_never_stops_a_running_turn()
    {
        var agent = FakeAgent.Exclusive();
        await using var world = await SessionWorld.CreateAsync(agent);
        var session = await world.StartAsync("one");

        var changed = await world.Harness.SendAsync(new ChangeSessionModeCommand(session.Id, AgentModes.Default));

        changed.Mode.Should().Be(AgentModes.Default);
        changed.IsLive.Should().BeTrue();
        agent.Sessions.Created.Should().ContainSingle().Which.Stopped.Should().BeFalse();
    }

    [Fact]
    public async Task Only_ended_sessions_are_archived_and_can_return()
    {
        await using var world = await SessionWorld.CreateAsync(FakeAgent.Exclusive());
        var session = await world.StartAsync("one");
        await ((Func<Task>)(() => world.Harness.SendAsync(new ArchiveSessionCommand(session.Id)))).Should().ThrowAsync<SessionArchiveActiveException>();
        await world.Harness.SendAsync(new StopSessionCommand(session.Id));

        var archived = await world.Harness.SendAsync(new ArchiveSessionCommand(session.Id));
        var again = await world.Harness.SendAsync(new ArchiveSessionCommand(session.Id));
        var restored = await world.Harness.SendAsync(new UnarchiveSessionCommand(session.Id));

        archived.ArchivedAt.Should().NotBeNull();
        again.Revision.Should().Be(archived.Revision);
        restored.ArchivedAt.Should().BeNull();
        restored.Revision.Should().BeGreaterThan(archived.Revision);
    }

    [Fact]
    public async Task Attachments_reach_the_agent_with_the_start_and_with_a_message()
    {
        var agent = FakeAgent.Exclusive();
        agent.Sessions.NextSession(new FakeAgentScript().Then(AgentEvents.Status(AgentStatus.Idle)));
        await using var world = await SessionWorld.CreateAsync(agent);
        var first = await StageAsync(world, "first.txt");
        var second = await StageAsync(world, "second.txt");

        var session = await world.Harness.SendAsync(new StartSessionCommand(agent.Id().Value, world.Lane.Id, "one", null, [first]));
        await world.UntilStatusAsync(session.Id, AgentSessionStatusContract.Idle);
        await world.Harness.SendAsync(new SendMessageCommand(session.Id, "two", [second]));

        var attachments = agent.Sessions.Created.Should().ContainSingle().Which.Sent.Select(prompt => prompt.Attachments.Should().ContainSingle().Which).ToList();
        attachments.Select(attachment => attachment.Name).Should().Equal("first.txt", "second.txt");
        attachments.Select(attachment => File.ReadAllText(attachment.Path)).Should().Equal("first.txt", "second.txt");
    }

    [Fact]
    public async Task Response_stays_unread_until_it_is_read_or_answered()
    {
        var agent = FakeAgent.Exclusive();
        agent.Sessions.NextSession(new FakeAgentScript()
            .Then(AgentEvents.Text("first"), AgentEvents.Status(AgentStatus.Idle))
            .Then(AgentEvents.Text("second"), AgentEvents.Status(AgentStatus.Idle))
            .Then());
        await using var world = await SessionWorld.CreateAsync(agent);
        var session = await world.StartAsync("one");
        await world.UntilUnreadAsync(session.Id, true);

        var read = await world.Harness.SendAsync(new MarkSessionReadCommand(session.Id));
        var again = await world.Harness.SendAsync(new MarkSessionReadCommand(session.Id));
        await world.Harness.SendAsync(new SendMessageCommand(session.Id, "two", []));

        again.Revision.Should().Be(read.Revision);
        await world.UntilUnreadAsync(session.Id, true);
        await world.Harness.SendAsync(new SendMessageCommand(session.Id, "three", []));
        await world.UntilUnreadAsync(session.Id, false);
    }

    private static async Task<Guid> StageAsync(SessionWorld world, string name)
    {
        await using var scope = world.Harness.Services.CreateAsyncScope();
        await using var work = scope.ServiceProvider.GetRequiredService<IUnitOfWorkFactory>().Begin();
        using var content = new MemoryStream(Encoding.UTF8.GetBytes(name));
        var staged = await scope.ServiceProvider.GetRequiredService<AttachmentStore>().StageAsync(work, name, "text/plain", content, TestContext.Current.CancellationToken);
        await work.CommitAsync(TestContext.Current.CancellationToken);
        return staged.Id;
    }

    private static FakeAgentScript CostTurn(double turnUsd, double totalUsd) =>
        new FakeAgentScript().Then(
            AgentEvents.Usage("haiku", 10, 5, turnUsd) with { Cost = new AgentCost(turnUsd, totalUsd, AgentCostSource.Reported) },
            AgentEvents.Status(AgentStatus.Idle));

    private static Task UntilTotalAsync(SessionWorld world, Guid sessionId, double expected) =>
        world.UntilAsync(async () => Math.Abs((await world.Harness.SessionAsync(sessionId)).TotalCostUsd.GetValueOrDefault() - expected) < 1e-9);
}
