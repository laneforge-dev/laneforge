namespace Laneforge.Agents.Models.Hooks;

public sealed record DefaultHookResult : AgentHookResult
{
    public static DefaultHookResult Instance { get; } = new();
}
