namespace Laneforge.Agents.Common.Sessions;

internal readonly record struct AgentExit(int? ExitCode, string ErrorTail, bool ConnectionLost)
{
    public static AgentExit Exited(int code, string errorTail) => new(code, errorTail, false);

    public static AgentExit Lost(string reason) => new(null, reason, true);

    public bool IsClean => ExitCode == 0;
}
