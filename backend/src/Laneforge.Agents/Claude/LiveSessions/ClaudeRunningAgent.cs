namespace Laneforge.Agents.Claude.LiveSessions;

internal sealed record ClaudeRunningAgent(string SessionId, int Pid, string Status, string Kind)
{
    public bool Matches(string sessionId) => string.Equals(SessionId, sessionId, StringComparison.OrdinalIgnoreCase);

    public bool IsIdle(string sessionId, int pid) => Pid == pid && Status == "idle" && Matches(sessionId);
}
