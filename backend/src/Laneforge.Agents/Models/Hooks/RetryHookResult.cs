namespace Laneforge.Agents.Models.Hooks;

public sealed record RetryHookResult : AgentHookResult
{
    public static RetryHookResult Instance { get; } = new();
}
