namespace Laneforge.Agents.Codex.Installation;

internal static class CodexReadinessMessages
{
    public const string DaemonProblem = "The Codex daemon is outdated or not signed in. Run `codex app-server daemon restart` in a terminal, then check again.";
    public const string NotSignedIn = "Codex is not signed in. Run `codex login`, then check again.";
    public const string HooksUntrusted = "Codex does not trust the Laneforge hooks yet. Install the hooks again, then check again.";
}
