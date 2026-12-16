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
        var readiness = await _codex.Agent.Installation.InspectAsync(
            _codex.SettingsWith(FakeAgentExecutables.CodexOld), TestContext.Current.CancellationToken);

        readiness.FailedStep.Should().Be(AgentReadinessStep.Version);
        readiness.Version.Should().Be("0.74.0");
        readiness.ExecutablePath.Should().Be(FakeAgentExecutables.CodexOld);
    }

    [Fact]
    public async Task Supported_signed_in_codex_with_trusted_hooks_is_ready()
    {
        var readiness = await _codex.Agent.Installation.InspectAsync(
            _codex.SettingsWith(FakeAgentExecutables.CodexReady), TestContext.Current.CancellationToken);

        readiness.State.Should().Be(AgentReadinessState.Ready);
        readiness.Version.Should().Be("0.177.1");
        readiness.FailedStep.Should().BeNull();
    }

    [Fact]
    public async Task Daemon_hook_access_denied_is_a_non_blocking_warning()
    {
        using var codex = new CodexHarness(useDaemon: true);
        await using var daemon = FakeCodexDaemon.Start(codex.Home, hooksExecutable: false);

        var readiness = await codex.Agent.Installation.InspectAsync(
            codex.SettingsWith(FakeAgentExecutables.CodexReady), TestContext.Current.CancellationToken);

        readiness.State.Should().Be(AgentReadinessState.Warning);
        readiness.IsUsable.Should().BeTrue();
        readiness.Warnings.Should().ContainSingle().Which.Kind.Should().Be(AgentReadinessWarningKind.HooksNotExecutable);
        readiness.Message.Text.Should().Contain("codex app-server daemon restart");
    }

    [Fact]
    public async Task Daemon_not_running_is_a_non_blocking_warning()
    {
        using var codex = new CodexHarness(useDaemon: true);

        var readiness = await codex.Agent.Installation.InspectAsync(
            codex.SettingsWith(FakeAgentExecutables.CodexReady), TestContext.Current.CancellationToken);

        AssertWarning(readiness, AgentReadinessWarningKind.DaemonNotRunning);
    }

    [Fact]
    public async Task Outdated_daemon_is_a_non_blocking_warning()
    {
        using var codex = new CodexHarness(useDaemon: true);
        await using var daemon = FakeCodexDaemon.Start(codex.Home, appServerVersion: "0.176.0");

        var readiness = await codex.Agent.Installation.InspectAsync(
            codex.SettingsWith(FakeAgentExecutables.CodexReady), TestContext.Current.CancellationToken);

        AssertWarning(readiness, AgentReadinessWarningKind.DaemonOutdated);
    }

    [Fact]
    public async Task Signed_out_daemon_is_a_non_blocking_warning()
    {
        using var codex = new CodexHarness(useDaemon: true);
        await using var daemon = FakeCodexDaemon.Start(codex.Home, signedIn: false);

        var readiness = await codex.Agent.Installation.InspectAsync(
            codex.SettingsWith(FakeAgentExecutables.CodexReady), TestContext.Current.CancellationToken);

        AssertWarning(readiness, AgentReadinessWarningKind.DaemonSignedOut);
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

    private static void AssertWarning(AgentReadiness readiness, AgentReadinessWarningKind kind)
    {
        readiness.State.Should().Be(AgentReadinessState.Warning);
        readiness.IsUsable.Should().BeTrue();
        readiness.Warnings.Should().ContainSingle().Which.Kind.Should().Be(kind);
        readiness.Message.Text.Should().Contain("codex app-server daemon restart");
    }
}
