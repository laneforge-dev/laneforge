namespace Laneforge.Agents.Claude;

internal static class ClaudeModes
{
    public static string ToCli(string mode) => mode switch
    {
        AgentModes.Default => "default",
        AgentModes.AcceptEdits => "acceptEdits",
        AgentModes.Plan => "plan",
        _ => throw new ArgumentOutOfRangeException(nameof(mode), mode, "Unknown agent mode.")
    };
}
