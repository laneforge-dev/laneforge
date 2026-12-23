namespace Laneforge.Agents.Models.Identity;

public static class AgentModes
{
    public const string Default = "default";
    public const string AcceptEdits = "acceptEdits";
    public const string Plan = "plan";
    public static IReadOnlyList<string> All { get; } = [Default, AcceptEdits, Plan];
}
