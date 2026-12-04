namespace Laneforge.Core.Agents.Models;

internal static class AgentModes
{
    public const string AcceptEdits = "acceptEdits";
    public const string Plan = "plan";
    public const string Default = "default";

    public static IReadOnlyList<string> All { get; } = [AcceptEdits, Plan, Default];
}
