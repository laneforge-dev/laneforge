using Laneforge.Agents.Models.Catalog;
using Laneforge.Agents.Models.Events;
using Laneforge.Agents.Models.Sessions;

namespace Laneforge.Agents.IntegrationTests.Codex;

public sealed class CodexModelTests : IDisposable
{
    private readonly CodexHarness _harness = new();

    [Fact]
    public async Task Model_list_is_read_from_the_app_server()
    {
        var catalog = await _harness.Agent.Models.ListAsync(_harness.Settings, TestContext.Current.CancellationToken);

        catalog.Models.Select(model => model.Id).Should().Equal("gpt-6.3-astra", "gpt-6-luna", "codex-mini");
    }

    [Fact]
    public async Task An_unavailable_codex_degrades_to_the_default_only()
    {
        var settings = _harness.SettingsWith(Path.Combine(_harness.Root, "missing-codex"));

        var catalog = await _harness.Agent.Models.ListAsync(settings, TestContext.Current.CancellationToken);

        catalog.Should().Be(AgentModelCatalog.Unavailable);
    }

    [Fact]
    public async Task Turns_carry_the_chosen_model_and_effort_and_a_change_applies_to_the_next_turn()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await _harness.Agent.Models.ListAsync(_harness.Settings, cancellationToken);
        var options = _harness.Options() with { Model = "gpt-6-luna", Effort = AgentEfforts.Max };
        await using var session = await _harness.Agent.Sessions.StartAsync(options, cancellationToken);
        var events = new SessionEvents(session, cancellationToken);

        await session.SendAsync(new AgentPrompt("MODEL first", []), cancellationToken);
        var first = await events.UntilAsync(IsIdle, cancellationToken);
        await session.ChangeModelAsync(null, null, cancellationToken);
        await session.SendAsync(new AgentPrompt("MODEL second", []), cancellationToken);
        var second = await events.UntilAsync(IsIdle, cancellationToken);

        first.OfType<TextReceived>().Should().ContainSingle().Which.Text.Should().Be("echo: MODEL first gpt-6-luna/xhigh");
        second.OfType<TextReceived>().Should().ContainSingle().Which.Text.Should().Be("echo: MODEL second gpt-6.3-astra/low");
    }

    public void Dispose() => _harness.Dispose();

    private static bool IsIdle(AgentEvent agentEvent) => agentEvent is StatusChanged { Status: AgentStatus.Idle };
}
