using Laneforge.Agents.Models.Catalog;
using Laneforge.Agents.Models.Events;
using Laneforge.Agents.Models.Sessions;

namespace Laneforge.Agents.IntegrationTests.Claude;

public sealed class ClaudeModelTests : IDisposable
{
    private readonly ClaudeHarness _harness = new();

    [Fact]
    public async Task The_chosen_model_starts_the_session_and_a_change_applies_to_the_next_turn()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var options = _harness.Options() with { Model = "opus", Effort = AgentEfforts.High };
        await using var session = await _harness.Agent.Sessions.StartAsync(options, cancellationToken);
        var events = new SessionEvents(session, cancellationToken);

        await session.SendAsync(new AgentPrompt("MODEL first", []), cancellationToken);
        var first = await events.UntilAsync(IsIdle, cancellationToken);
        await session.ChangeModelAsync("sonnet", AgentEfforts.Low, cancellationToken);
        await session.SendAsync(new AgentPrompt("MODEL second", []), cancellationToken);
        var second = await events.UntilAsync(IsIdle, cancellationToken);

        first.OfType<TextReceived>().Select(text => text.Text).Should().Contain(text => text.Contains("opus/high", StringComparison.Ordinal));
        second.OfType<TextReceived>().Select(text => text.Text).Should().Contain(text => text.Contains("sonnet/low", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Without_a_model_the_cli_default_is_used()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var session = await _harness.Agent.Sessions.StartAsync(_harness.Options(), cancellationToken);
        var events = new SessionEvents(session, cancellationToken);

        await session.SendAsync(new AgentPrompt("MODEL check", []), cancellationToken);
        var seen = await events.UntilAsync(IsIdle, cancellationToken);

        seen.OfType<TextReceived>().Select(text => text.Text).Should().Contain(text => text.Contains("default/default", StringComparison.Ordinal));
    }

    public void Dispose() => _harness.Dispose();

    private static bool IsIdle(AgentEvent agentEvent) => agentEvent is StatusChanged { Status: AgentStatus.Idle };
}
