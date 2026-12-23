using Laneforge.Agents.Exceptions;
using Laneforge.Agents.Models.Events;
using Laneforge.Agents.Models.Hooks;
using Laneforge.Agents.Models.PendingInputs;
using Laneforge.App.Abstraction.Live;
using Laneforge.App.IntegrationTests.Sessions.Support;
using Laneforge.App.IntegrationTests.Support;
using Laneforge.App.Sessions.Exceptions;
using Laneforge.App.Sessions.PendingInputs.Answer;
using Laneforge.App.Sessions.PendingInputs.Dismiss;
using Laneforge.App.Sessions.PendingInputs.List;
using Laneforge.App.Sessions.Start;
using Laneforge.Contracts.Sessions.Models;
using Laneforge.Testing.Agents;
using Laneforge.Testing.Async;

namespace Laneforge.App.IntegrationTests.Sessions;

public sealed class PendingInputTests
{
    [Fact]
    public async Task Managed_request_is_answered_through_the_agent()
    {
        var agent = FakeAgent.Exclusive();
        agent.Sessions.NextSession(new FakeAgentScript().Then(AgentEvents.Approval("req-1", "Bash")));
        await using var world = await SessionWorld.CreateAsync(agent);
        var started = await world.Harness.SendAsync(new StartSessionCommand(agent.Id().Value, world.Lane.Id, "go", null, []));
        var open = await OpenAsync(world.Harness);

        var answered = await world.Harness.SendAsync(new AnswerPendingInputCommand(open.Id, PendingInputDecisionContract.Allow, null, new Dictionary<string, string>(), null));

        answered.Status.Should().Be(PendingInputStatusContract.Answered);
        open.SessionId.Should().Be(started.Id);
        agent.Sessions.Created[0].Responses.Should().ContainSingle().Which.Decision.Should().Be(PendingInputDecision.Allow);
        var events = await world.Harness.EventsAsync(started.Id);
        events.Select(row => row.Kind).Should().Contain("inputClosed");
    }

    [Fact]
    public async Task Answering_twice_is_a_conflict()
    {
        var agent = FakeAgent.Exclusive();
        agent.Sessions.NextSession(new FakeAgentScript().Then(AgentEvents.Approval("req-1", "Bash")));
        await using var world = await SessionWorld.CreateAsync(agent);
        await world.Harness.SendAsync(new StartSessionCommand(agent.Id().Value, world.Lane.Id, "go", null, []));
        var open = await OpenAsync(world.Harness);
        await world.Harness.SendAsync(new AnswerPendingInputCommand(open.Id, PendingInputDecisionContract.Deny, null, new Dictionary<string, string>(), null));

        var act = () => world.Harness.SendAsync(new AnswerPendingInputCommand(open.Id, PendingInputDecisionContract.Deny, null, new Dictionary<string, string>(), null));

        await act.Should().ThrowAsync<PendingInputResolvedException>();
    }

    [Fact]
    public async Task Allow_for_session_also_allows_the_open_requests_the_grant_covers()
    {
        var agent = FakeAgent.Exclusive();
        agent.Sessions.NextSession(new FakeAgentScript().Then(
            Tool("req-1", "mcp__x__y", "a"),
            Tool("req-2", "mcp__x__y", "b"),
            Tool("req-3", "mcp__x__z", "a")));
        await using var world = await SessionWorld.CreateAsync(agent);
        await world.Harness.SendAsync(new StartSessionCommand(agent.Id().Value, world.Lane.Id, "go", null, []));
        var open = await OpenAsync(world.Harness, 3);

        await AnswerAsync(world.Harness, open.Single(input => input is { ToolName: "mcp__x__y", Detail: "a" }), PendingInputDecisionContract.AllowForSession);

        (await OpenAsync(world.Harness, 1)).Should().ContainSingle().Which.ToolName.Should().Be("mcp__x__z");
        agent.Sessions.Created[0].Responses.Select(answer => answer.Decision).Should().Equal(PendingInputDecision.AllowForSession, PendingInputDecision.Allow);
    }

    [Fact]
    public async Task Allow_for_session_keeps_a_covered_request_open_when_the_agent_refuses_its_answer()
    {
        var agent = FakeAgent.Exclusive();
        agent.Sessions.NextSession(new FakeAgentScript().Then(
            Tool("req-1", "mcp__x__y", "a"),
            Tool("req-2", "mcp__x__y", "b"),
            Tool("req-3", "mcp__x__y", "c")));
        await using var world = await SessionWorld.CreateAsync(agent);
        await world.Harness.SendAsync(new StartSessionCommand(agent.Id().Value, world.Lane.Id, "go", null, []));
        var open = await OpenAsync(world.Harness, 3);
        agent.Sessions.Created[0].FailResponse("req-2", new AgentSendFailedException(agent.Id(), "The agent is gone.", new AgentFailure(AgentFailureReason.SessionMissing)));

        var answered = await AnswerAsync(world.Harness, open.Single(input => input.Detail == "a"), PendingInputDecisionContract.AllowForSession);

        answered.Status.Should().Be(PendingInputStatusContract.Answered);
        (await OpenAsync(world.Harness, 1)).Should().ContainSingle().Which.Detail.Should().Be("b");
    }

    [Fact]
    public async Task Allow_for_session_keeps_other_commands_open()
    {
        var agent = FakeAgent.Exclusive();
        agent.Sessions.NextSession(new FakeAgentScript().Then(
            Command("req-1", "git status"),
            Command("req-2", "git status"),
            Command("req-3", "git push")));
        await using var world = await SessionWorld.CreateAsync(agent);
        await world.Harness.SendAsync(new StartSessionCommand(agent.Id().Value, world.Lane.Id, "go", null, []));
        var open = await OpenAsync(world.Harness, 3);

        await AnswerAsync(world.Harness, open.First(input => input.Detail == "git status"), PendingInputDecisionContract.AllowForSession);

        (await OpenAsync(world.Harness, 1)).Should().ContainSingle().Which.Detail.Should().Be("git push");
    }

    [Fact]
    public async Task Allow_once_keeps_identical_requests_open()
    {
        var agent = FakeAgent.Exclusive();
        agent.Sessions.NextSession(new FakeAgentScript().Then(Command("req-1", "git status"), Command("req-2", "git status")));
        await using var world = await SessionWorld.CreateAsync(agent);
        await world.Harness.SendAsync(new StartSessionCommand(agent.Id().Value, world.Lane.Id, "go", null, []));
        var open = await OpenAsync(world.Harness, 2);

        await AnswerAsync(world.Harness, open[0], PendingInputDecisionContract.Allow);

        (await OpenAsync(world.Harness, 1)).Should().ContainSingle().Which.Id.Should().Be(open[1].Id);
    }

    [Fact]
    public async Task Hook_request_waits_for_the_answer()
    {
        var agent = FakeAgent.Exclusive();
        await using var world = await SessionWorld.CreateAsync(agent);
        await world.AddObservedAsync("ext-1");

        var hook = world.Harness.HookAsync(agent, AgentHookKind.PermissionRequest, Ask("ext-1", "fp-1"));
        var open = await OpenAsync(world.Harness);
        hook.IsCompleted.Should().BeFalse();
        await world.Harness.SendAsync(new AnswerPendingInputCommand(open.Id, PendingInputDecisionContract.Allow, null, new Dictionary<string, string>(), null));
        var reply = await hook;
        reply.Body?.Dispose();

        reply.Status.Should().Be(HookReplyStatus.Answered);
        agent.Hooks.Formatted.OfType<AnswerHookResult>().Should().ContainSingle().Which.Answer!.Decision.Should().Be(PendingInputDecision.Allow);
    }

    [Fact]
    public async Task Hook_request_from_a_session_the_app_runs_opens_no_second_input()
    {
        var agent = FakeAgent.Exclusive();
        agent.Sessions.NextSession(new FakeAgentSession("ext-1", new FakeAgentScript().Then(AgentEvents.Approval("req-1", "Bash"))));
        await using var world = await SessionWorld.CreateAsync(agent);
        await world.Harness.SendAsync(new StartSessionCommand(agent.Id().Value, world.Lane.Id, "go", null, []));
        var managed = await OpenAsync(world.Harness);

        var reply = await world.Harness.HookAsync(agent, AgentHookKind.PermissionRequest, Ask("ext-1", "req-1"));
        reply.Body?.Dispose();

        reply.Status.Should().Be(HookReplyStatus.Default);
        var open = await world.Harness.QueryAsync(new GetPendingInputsQuery(PendingInputStateContract.Open, null, 20));
        open.Should().ContainSingle().Which.Id.Should().Be(managed.Id);
    }

    [Fact]
    public async Task Hook_request_expires_after_the_timeout()
    {
        var agent = FakeAgent.Exclusive();
        await using var world = await SessionWorld.CreateAsync(agent);
        await world.AddObservedAsync("ext-1");

        var hook = world.Harness.HookAsync(agent, AgentHookKind.PermissionRequest, Ask("ext-1", "fp-1"));
        await OpenAsync(world.Harness);
        var reply = await world.Harness.AdvanceUntilDoneAsync(hook, TimeSpan.FromMinutes(10));
        reply.Body?.Dispose();

        reply.Status.Should().Be(HookReplyStatus.Default);
        var resolved = await world.Harness.QueryAsync(new GetPendingInputsQuery(PendingInputStateContract.Resolved, null, 20));
        resolved.Should().ContainSingle().Which.Status.Should().Be(PendingInputStatusContract.Expired);
    }

    [Fact]
    public async Task Only_elicitations_can_be_dismissed()
    {
        var agent = FakeAgent.Exclusive();
        await using var world = await SessionWorld.CreateAsync(agent);
        await world.AddObservedAsync("ext-1");
        var hook = world.Harness.HookAsync(agent, AgentHookKind.PermissionRequest, Ask("ext-1", "fp-1"));
        var open = await OpenAsync(world.Harness);

        var act = () => world.Harness.SendAsync(new DismissPendingInputCommand(open.Id));

        await act.Should().ThrowAsync<LaneforgeException>();
        (await world.Harness.AdvanceUntilDoneAsync(hook, TimeSpan.FromMinutes(10))).Body?.Dispose();
    }

    private static InputRequestedHookRequest Ask(string externalSessionId, string fingerprint) =>
        new(externalSessionId, null, AgentEvents.Approval("hook-" + fingerprint, "Bash").Request, fingerprint, ReadOnlyMemory<byte>.Empty);

    private static InputRequested Command(string requestId, string command) =>
        new(new PendingInputRequest(requestId, PendingInputKind.Approval, PendingInputAction.RunCommand, command, null, "/repo", "Bash", null, null, true, false, []));

    private static InputRequested Tool(string requestId, string toolName, string detail) =>
        new(new PendingInputRequest(requestId, PendingInputKind.Approval, PendingInputAction.UseTool, detail, null, null, toolName, null, null, true, false, []) { CanAllowWholeTool = true });

    private static Task<PendingInputContract> AnswerAsync(Testing.Hosting.AppHarness harness, PendingInputContract input, PendingInputDecisionContract decision) =>
        harness.SendAsync(new AnswerPendingInputCommand(input.Id, decision, null, new Dictionary<string, string>(), null));

    private static async Task<PendingInputContract> OpenAsync(Testing.Hosting.AppHarness harness) => (await OpenAsync(harness, 1)).Single();

    private static async Task<IReadOnlyList<PendingInputContract>> OpenAsync(Testing.Hosting.AppHarness harness, int count)
    {
        IReadOnlyList<PendingInputContract> open = [];
        await Eventually.UntilAsync(async _ =>
        {
            open = await harness.QueryAsync(new GetPendingInputsQuery(PendingInputStateContract.Open, null, 20));
            return open.Count == count;
        }, cancellationToken: TestContext.Current.CancellationToken);
        return open;
    }
}
