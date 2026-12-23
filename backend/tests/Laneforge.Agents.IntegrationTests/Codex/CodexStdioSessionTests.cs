using Laneforge.Agents.Models.Events;
using Laneforge.Agents.Models.PendingInputs;
using Laneforge.Agents.Models.Sessions;

namespace Laneforge.Agents.IntegrationTests.Codex;

public sealed class CodexStdioSessionTests : IDisposable
{
    private readonly CodexHarness _harness = new();

    [Fact]
    public async Task Start_and_send_reports_text_usage_and_idle()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var session = await _harness.Agent.Sessions.StartAsync(_harness.Options(), cancellationToken);
        var events = new SessionEvents(session, cancellationToken);

        await session.SendAsync(new AgentPrompt("hello", []), cancellationToken);
        var seen = await events.UntilAsync(IsIdle, cancellationToken);

        session.ExternalSessionId.Should().StartWith("fake-thread-");
        seen.OfType<TextReceived>().Should().ContainSingle().Which.Text.Should().Be("echo: hello");
        var usage = seen.OfType<UsageReported>().Should().ContainSingle().Which.Usage;
        usage.InputTokens.Should().Be(100);
        usage.OutputTokens.Should().Be(20);
        usage.Model.Should().Be("gpt-5-codex");
        await session.StopAsync(cancellationToken);
        var ended = await events.UntilAsync(agentEvent => agentEvent is StatusChanged { Status: AgentStatus.Stopped }, cancellationToken);
        ended.OfType<StatusChanged>().Should().ContainSingle(changed => changed.Status == AgentStatus.Stopped);
    }

    [Fact]
    public async Task Command_approval_round_trip_accepts()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var session = await _harness.Agent.Sessions.StartAsync(_harness.Options(), cancellationToken);
        var events = new SessionEvents(session, cancellationToken);

        await session.SendAsync(new AgentPrompt("APPROVE please", []), cancellationToken);
        var requested = (await events.UntilAsync(agentEvent => agentEvent is InputRequested, cancellationToken)).OfType<InputRequested>().Single().Request;
        await session.RespondAsync(requested.RequestId, new PendingInputAnswer(PendingInputDecision.Allow, null, null, new Dictionary<string, string>()), cancellationToken);
        var seen = await events.UntilAsync(IsIdle, cancellationToken);

        requested.Action.Should().Be(PendingInputAction.RunCommand);
        requested.Detail.Should().Be("rm -rf build");
        seen.OfType<ToolFinished>().Should().ContainSingle().Which.Text.Should().Be("accept");
    }

    [Fact]
    public async Task File_approval_with_string_id_round_trip_declines()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var session = await _harness.Agent.Sessions.StartAsync(_harness.Options(), cancellationToken);
        var events = new SessionEvents(session, cancellationToken);

        await session.SendAsync(new AgentPrompt("APPROVEFILE now", []), cancellationToken);
        var requested = (await events.UntilAsync(agentEvent => agentEvent is InputRequested, cancellationToken)).OfType<InputRequested>().Single().Request;
        await session.RespondAsync(requested.RequestId, new PendingInputAnswer(PendingInputDecision.Deny, null, null, new Dictionary<string, string>()), cancellationToken);
        var seen = await events.UntilAsync(IsIdle, cancellationToken);

        seen.OfType<TextReceived>().Select(text => text.Text).Should().Contain("decision: decline");
    }

    [Fact]
    public async Task Deny_reason_reaches_codex_as_the_user_answer_after_the_turn()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var session = await _harness.Agent.Sessions.StartAsync(_harness.Options(), cancellationToken);
        var events = new SessionEvents(session, cancellationToken);

        await session.SendAsync(new AgentPrompt("APPROVE please", []), cancellationToken);
        var requested = (await events.UntilAsync(agentEvent => agentEvent is InputRequested, cancellationToken)).OfType<InputRequested>().Single().Request;
        await session.RespondAsync(requested.RequestId, new PendingInputAnswer(PendingInputDecision.Deny, " Use make clean. ", null, new Dictionary<string, string>()), cancellationToken);
        var seen = await events.UntilAsync(agentEvent => agentEvent is TextReceived { Text: "echo: The user denied this request: Use make clean." }, cancellationToken);

        seen.OfType<ToolFinished>().Should().ContainSingle().Which.Text.Should().Be("decline");
    }

    [Fact]
    public async Task Resume_of_a_thread_with_an_active_writer_forks()
    {
        var cancellationToken = TestContext.Current.CancellationToken;

        await using var session = await _harness.Agent.Sessions.ResumeAsync("active-writer-thread", _harness.Options(), cancellationToken);

        session.ExternalSessionId.Should().Be("forked-active-writer-thread");
    }

    [Fact]
    public async Task Fork_returns_a_new_thread()
    {
        var cancellationToken = TestContext.Current.CancellationToken;

        await using var session = await _harness.Agent.Sessions.ForkAsync("thread-9", _harness.Options(), cancellationToken);

        session.ExternalSessionId.Should().Be("forked-thread-9");
    }

    [Fact]
    public async Task Interrupt_without_active_turn_is_ignored()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var session = await _harness.Agent.Sessions.StartAsync(_harness.Options(), cancellationToken);
        var events = new SessionEvents(session, cancellationToken);

        await session.SendAsync(new AgentPrompt("NOACTIVE", []), cancellationToken);
        await events.UntilAsync(agentEvent => agentEvent is TextReceived, cancellationToken);
        var act = () => session.InterruptAsync(cancellationToken);

        await act.Should().NotThrowAsync();
    }

    [Fact]
    public async Task Crash_reports_failed_status()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var session = await _harness.Agent.Sessions.StartAsync(_harness.Options(), cancellationToken);
        var events = new SessionEvents(session, cancellationToken);

        await session.SendAsync(new AgentPrompt("CRASH", []), cancellationToken);
        var seen = await events.UntilAsync(agentEvent => agentEvent is StatusChanged { Status: AgentStatus.Failed }, cancellationToken);

        seen.OfType<StatusChanged>().Should().Contain(changed => changed.Status == AgentStatus.Failed);
    }

    public void Dispose() => _harness.Dispose();

    private static bool IsIdle(AgentEvent agentEvent) => agentEvent is StatusChanged { Status: AgentStatus.Idle };
}
