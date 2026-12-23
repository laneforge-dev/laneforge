namespace Laneforge.Agents.Models.Hooks;

public sealed record AllowToolHookResult : AgentHookResult
{
    public static AllowToolHookResult Instance { get; } = new();
}
