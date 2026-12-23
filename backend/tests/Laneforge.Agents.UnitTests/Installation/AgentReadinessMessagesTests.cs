using Laneforge.Agents.Claude;
using Laneforge.Agents.Codex.Installation;
using Laneforge.Agents.Common.Installation;

namespace Laneforge.Agents.UnitTests.Installation;

public sealed class AgentReadinessMessagesTests
{
    [Fact]
    public void Sign_in_hint_names_the_command_as_plain_text() =>
        AgentReadinessMessages.NotSignedIn(ClaudeAgent.Definition, "claude auth login").Text
            .Should().Be("Claude is not signed in. Run claude auth login in a terminal, then check again.");

    [Fact]
    public void Daemon_hint_names_the_command_as_plain_text() =>
        CodexReadinessMessages.DaemonProblem.Text.Should().NotContain("`").And.Contain("Run codex app-server daemon restart in a terminal");
}
