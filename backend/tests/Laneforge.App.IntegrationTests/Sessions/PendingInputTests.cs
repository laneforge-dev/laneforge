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
        var started = await world.Harness.SendAsync(new StartSessionCommand(agent.Id().Value, world.Lane.Id, "go", null, null, null, []));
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
        await world.Harness.SendAsync(new StartSessionCommand(agent.Id().Value, world.Lane.Id, "go", null, null, null, []));
        var open = await OpenAsync(world.Harness);
        await world.Harness.SendAsync(new AnswerPendingInputCommand(open.Id, PendingInputDecisionContract.Deny, null, new Dictionary<string, string>(), null));

        var act = () => world.Harness.SendAsync(new AnswerPendingInputCommand(open.Id, PendingInputDecisionContract.Deny, null, new Dictionary<string, string>(), null));

        await act.Should().ThrowAsync<PendingInputResolvedException>();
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

    private static async Task<PendingInputContract> OpenAsync(Testing.Hosting.AppHarness harness)
    {
        IReadOnlyList<PendingInputContract> open = [];
        await Eventually.UntilAsync(async _ =>
        {
            open = await harness.QueryAsync(new GetPendingInputsQuery(PendingInputStateContract.Open, null, 20));
            return open.Count > 0;
        }, cancellationToken: TestContext.Current.CancellationToken);
        return open.Single();
    }
}
