using Laneforge.Agents.IntegrationTests.Claude;
using Laneforge.Agents.IntegrationTests.Codex;
using Laneforge.Agents.Models.Identity;
using Laneforge.Agents.Models.Installation;

namespace Laneforge.Agents.IntegrationTests;

public sealed class InstallationTests : IDisposable
{
    private readonly ClaudeHarness _claude = new();
    private readonly CodexHarness _codex = new();

    [Fact]
    public async Task Missing_executable_fails_the_executable_step()
    {
        var readiness = await _codex.Agent.Installation.InspectAsync(
            new AgentSettings(Path.Combine(_codex.Root, "missing-codex")), TestContext.Current.CancellationToken);

        readiness.State.Should().Be(AgentReadinessState.NotReady);
        readiness.FailedStep.Should().Be(AgentReadinessStep.Executable);
    }

    [Fact]
    public async Task Old_codex_fails_the_version_step()
    {
        var readiness = await _codex.Agent.Installation.InspectAsync(_codex.Settings, TestContext.Current.CancellationToken);

        readiness.FailedStep.Should().Be(AgentReadinessStep.Version);
        readiness.Version.Should().Be("0.74.0");
        readiness.ExecutablePath.Should().Be(FakeAgentExecutables.Codex);
    }

    [Fact]
    public async Task Old_claude_fails_the_version_step()
    {
        var readiness = await _claude.Agent.Installation.InspectAsync(_claude.Options().Settings, TestContext.Current.CancellationToken);

        readiness.FailedStep.Should().Be(AgentReadinessStep.Version);
        readiness.Version.Should().Be("2.0.45");
    }

    public void Dispose()
    {
        _claude.Dispose();
        _codex.Dispose();
    }
}
