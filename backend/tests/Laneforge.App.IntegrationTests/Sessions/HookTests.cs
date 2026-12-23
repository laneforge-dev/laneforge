using Laneforge.Agents.Models.Events;
using Laneforge.Agents.Models.Hooks;
using Laneforge.App.Abstraction.Live;
using Laneforge.App.IntegrationTests.Sessions.Support;
using Laneforge.App.IntegrationTests.Support;
using Laneforge.App.Live.Models;
using Laneforge.App.Persistence;
using Laneforge.App.Sessions.Send;
using Laneforge.Contracts.Sessions.Models;
using Laneforge.Testing.Agents;
using Laneforge.Testing.Async;
using Laneforge.Testing.Hosting;

namespace Laneforge.App.IntegrationTests.Sessions;

public sealed class HookTests
{
    [Fact]
    public async Task Unknown_session_gets_the_default_answer_when_discovery_is_off()
    {
        var agent = FakeAgent.Exclusive();
        await using var world = await SessionWorld.CreateAsync(agent);

        var reply = await world.Harness.HookAsync(agent, AgentHookKind.Stop, new TurnStoppedHookRequest("unknown", null, false, ReadOnlyMemory<byte>.Empty));
        reply.Body?.Dispose();

        reply.Status.Should().Be(HookReplyStatus.Default);
        agent.Hooks.Formatted.Should().AllBeOfType<DefaultHookResult>();
    }

    [Fact]
    public async Task Wait_returns_queued_messages_as_a_continue()
    {
        var agent = FakeAgent.Exclusive();
        await using var world = await SessionWorld.CreateAsync(agent);
        var session = await world.AddObservedAsync("ext-1");
        (await world.Harness.HookAsync(agent, AgentHookKind.SessionStart, Started())).Body?.Dispose();
        await world.Harness.SendAsync(new SendMessageCommand(session.Id, "queued", []));

        var reply = await world.Harness.HookAsync(agent, AgentHookKind.Wait, Waiting());
        reply.Body?.Dispose();

        reply.Status.Should().Be(HookReplyStatus.Answered);
        agent.Hooks.Formatted.OfType<ContinueHookResult>().Should().ContainSingle().Which.Prompt.Should().Contain("queued");
    }

    [Fact]
    public async Task Wait_is_woken_by_a_new_message()
    {
        var agent = FakeAgent.Exclusive();
        await using var world = await SessionWorld.CreateAsync(agent);
        var session = await world.AddObservedAsync("ext-1");
        (await world.Harness.HookAsync(agent, AgentHookKind.SessionStart, Started())).Body?.Dispose();

        var wait = world.Harness.HookAsync(agent, AgentHookKind.Wait, Waiting());
        await Task.Delay(50, TestContext.Current.CancellationToken);
        await world.Harness.SendAsync(new SendMessageCommand(session.Id, "wake", []));
        var reply = await wait;
        reply.Body?.Dispose();

        reply.Status.Should().Be(HookReplyStatus.Answered);
    }

    [Fact]
    public async Task A_message_sent_while_the_wait_begins_is_not_missed()
    {
        var agent = FakeAgent.Exclusive();
        Func<Task> beforeWait = () => Task.CompletedTask;
        await using var world = await SessionWorld.CreateAsync(agent, builder =>
            builder.WithServices(services => BeforeWaitRuntimeFactory.Register(services, () => beforeWait())));
        var session = await world.AddObservedAsync("ext-1");
        (await world.Harness.HookAsync(agent, AgentHookKind.SessionStart, Started())).Body?.Dispose();
        beforeWait = () => world.Harness.SendAsync(new SendMessageCommand(session.Id, "wake", []));

        var reply = await world.Harness.HookAsync(agent, AgentHookKind.Wait, Waiting()).WaitAsync(TimeSpan.FromSeconds(30), TestContext.Current.CancellationToken);
        reply.Body?.Dispose();

        reply.Status.Should().Be(HookReplyStatus.Answered);
    }

    [Fact]
    public async Task Wait_times_out_with_a_retry()
    {
        var agent = FakeAgent.Exclusive();
        await using var world = await SessionWorld.CreateAsync(agent);
        await world.AddObservedAsync("ext-1");

        var wait = world.Harness.HookAsync(agent, AgentHookKind.Wait, Waiting());
        var reply = await world.Harness.AdvanceUntilDoneAsync(wait, TimeSpan.FromMinutes(1));
        reply.Body?.Dispose();

        reply.Status.Should().Be(HookReplyStatus.Retry);
    }

    [Fact]
    public async Task Wait_of_a_session_run_by_the_app_does_not_block()
    {
        var agent = FakeAgent.Exclusive();
        agent.Sessions.NextSession(new FakeAgentScript().Then(AgentEvents.Text("Hello"), AgentEvents.Status(AgentStatus.Idle, "ext-1")));
        await using var world = await SessionWorld.CreateAsync(agent);
        var session = await world.StartAsync("hi");
        await world.UntilStatusAsync(session.Id, AgentSessionStatusContract.Idle);

        var reply = await world.Harness.HookAsync(agent, AgentHookKind.Wait, Waiting()).WaitAsync(TestTimeouts.Default, TestContext.Current.CancellationToken);
        reply.Body?.Dispose();

        reply.Status.Should().Be(HookReplyStatus.Default);
    }

    [Fact]
    public async Task Turn_stop_after_continuing_returns_the_default()
    {
        var agent = FakeAgent.Exclusive();
        await using var world = await SessionWorld.CreateAsync(agent);
        var session = await world.AddObservedAsync("ext-1");
        (await world.Harness.HookAsync(agent, AgentHookKind.SessionStart, Started())).Body?.Dispose();
        await world.Harness.SendAsync(new SendMessageCommand(session.Id, "queued", []));

        var reply = await world.Harness.HookAsync(agent, AgentHookKind.Stop, new TurnStoppedHookRequest("ext-1", null, true, ReadOnlyMemory<byte>.Empty));
        reply.Body?.Dispose();

        reply.Status.Should().Be(HookReplyStatus.Default);
    }

    [Fact]
    public async Task Session_end_drops_queued_messages()
    {
        var agent = FakeAgent.Exclusive();
        await using var world = await SessionWorld.CreateAsync(agent);
        var session = await world.AddObservedAsync("ext-1");
        (await world.Harness.HookAsync(agent, AgentHookKind.SessionStart, Started())).Body?.Dispose();
        await world.Harness.SendAsync(new SendMessageCommand(session.Id, "queued", []));

        var reply = await world.Harness.HookAsync(agent, AgentHookKind.SessionEnd, new SessionEndedHookRequest("ext-1", null, ReadOnlyMemory<byte>.Empty));
        reply.Body?.Dispose();

        var rows = await world.Harness.LoadAsync((store, token) => store.LiveMessages.Where(row => row.SessionId == session.Id).ToListAsync(token));
        rows.Should().ContainSingle().Which.State.Should().Be(LiveMessageState.Dropped);
    }

    [Fact]
    public async Task Share_file_registers_media()
    {
        var agent = FakeAgent.Exclusive();
        await using var world = await SessionWorld.CreateAsync(agent);
        await world.AddObservedAsync("ext-1");
        var path = Path.Join(world.Harness.DataRoot, "report.txt");
        await File.WriteAllTextAsync(path, "hello", TestContext.Current.CancellationToken);

        var reply = await world.Harness.HookAsync(agent, AgentHookKind.ShareFile, new ShareFileHookRequest("ext-1", null, path, "Report", ReadOnlyMemory<byte>.Empty));
        reply.Body?.Dispose();

        reply.Status.Should().Be(HookReplyStatus.Answered);
        agent.Hooks.Formatted.OfType<AnswerHookResult>().Should().ContainSingle().Which.ShareFile!.MediaId.Should().NotBeNull();
    }

    [Fact]
    public async Task Share_file_of_a_missing_file_answers_with_an_error()
    {
        var agent = FakeAgent.Exclusive();
        await using var world = await SessionWorld.CreateAsync(agent);
        await world.AddObservedAsync("ext-1");

        var reply = await world.Harness.HookAsync(agent, AgentHookKind.ShareFile, new ShareFileHookRequest("ext-1", null, "/missing/file.txt", null, ReadOnlyMemory<byte>.Empty));
        reply.Body?.Dispose();

        var answer = agent.Hooks.Formatted.OfType<AnswerHookResult>().Should().ContainSingle().Subject.ShareFile!;
        answer.MediaId.Should().BeNull();
        answer.Error.Should().Contain("/missing/file.txt");
    }

    private static SessionStartedHookRequest Started() => new("ext-1", null, ReadOnlyMemory<byte>.Empty);

    private static WaitingHookRequest Waiting() => new("ext-1", null, ReadOnlyMemory<byte>.Empty);
}
