using Laneforge.Agents.Models.Events;
using Laneforge.Agents.Models.PendingInputs;
using Laneforge.Agents.Models.Sessions;

namespace Laneforge.Agents.IntegrationTests.Claude;

public sealed class ClaudeSessionTests : IDisposable
{
    private readonly ClaudeHarness _harness = new();

    [Fact]
    public async Task Start_and_send_reports_text_usage_and_idle()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var session = await _harness.Agent.Sessions.StartAsync(_harness.Options(), cancellationToken);
        var events = new SessionEvents(session, cancellationToken);

        await session.SendAsync(new AgentPrompt("hello", []), cancellationToken);
        var seen = await events.UntilAsync(IsIdle, cancellationToken);

        seen.OfType<TextReceived>().Should().NotBeEmpty();
        seen.OfType<UsageReported>().Should().ContainSingle().Which.Usage.OutputTokens.Should().Be(5);
        session.ExternalSessionId.Should().StartWith("fake-session-");
    }

    [Fact]
    public async Task Permission_round_trip_allows()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var session = await _harness.Agent.Sessions.StartAsync(_harness.Options(), cancellationToken);
        var events = new SessionEvents(session, cancellationToken);

        await session.SendAsync(new AgentPrompt("ASK:ls", []), cancellationToken);
        var requested = (await events.UntilAsync(agentEvent => agentEvent is InputRequested, cancellationToken)).OfType<InputRequested>().Single().Request;
        await session.RespondAsync(requested.RequestId, new PendingInputAnswer(PendingInputDecision.Allow, null, null, new Dictionary<string, string>()), cancellationToken);
        var seen = await events.UntilAsync(IsIdle, cancellationToken);

        requested.ToolName.Should().Be("Bash");
        seen.OfType<TextReceived>().Select(text => text.Text).Should().Contain("allowed: ls");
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
