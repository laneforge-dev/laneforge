using Laneforge.Agents.Texts;

namespace Laneforge.Agents.Codex.Installation;

internal static class CodexReadinessMessages
{
    public const string LoginCommand = "codex login";
    private const string RestartCommand = "codex app-server daemon restart";

    public static readonly DisplayText DaemonProblem = new(
        AgentsTextCodes.ReadinessDaemonProblem,
        $"The Codex app server is outdated or not signed in. Run {RestartCommand} in a terminal, then check again.",
        new ErrorValues { { "command", RestartCommand } });
}
