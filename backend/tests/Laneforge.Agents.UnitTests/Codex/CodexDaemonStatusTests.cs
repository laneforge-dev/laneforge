using Laneforge.Agents.Codex.Daemon;

namespace Laneforge.Agents.UnitTests.Codex;

public sealed class CodexDaemonStatusTests
{
    [Fact]
    public void Running_daemon_with_socket_is_parsed()
    {
        var status = CodexDaemon.Parse("""{"status":"running","cliVersion":"0.177.1","appServerVersion":"0.177.1","socketPath":"/tmp/x.sock"}""");

        status.Running.Should().BeTrue();
        status.SocketPath.Should().Be("/tmp/x.sock");
        status.Outdated.Should().BeFalse();
        status.Usable.Should().BeFalse();
        (status with { SignedIn = true }).Usable.Should().BeTrue();
    }

    [Fact]
    public void Older_app_server_is_outdated() =>
        (CodexDaemon.Parse("""{"status":"running","cliVersion":"0.178.0","appServerVersion":"0.177.0","socketPath":"/s"}""") with { SignedIn = true })
            .Should().Match<CodexDaemonStatus>(status => status.Outdated && !status.Usable);

    [Theory]
    [InlineData("""{"status":"stopped"}""")]
    [InlineData("not json")]
    public void Stopped_or_unreadable_is_not_running(string output) =>
        CodexDaemon.Parse(output).Running.Should().BeFalse();
}
