namespace Laneforge.Cli.Features.Claude;

internal sealed record ClaudeAgent(string SessionId, int Pid, string Status)
{
    public bool IsIdleSession(ClaudeSession session, int pid) =>
        Pid == pid && Status == "idle" && Matches(session);

    public bool Matches(ClaudeSession session) =>
        string.Equals(SessionId, session.SessionId, StringComparison.OrdinalIgnoreCase);
}
