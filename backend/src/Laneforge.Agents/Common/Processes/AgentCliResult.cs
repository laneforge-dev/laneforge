namespace Laneforge.Agents.Common.Processes;

internal sealed record AgentCliResult(bool Started, int ExitCode, string Output, string Error, bool TimedOut)
{
    public static AgentCliResult NotStarted(string error) => new(false, -1, string.Empty, error, false);

    public bool Succeeded => Started && ExitCode == 0 && !TimedOut;
}
