namespace Laneforge.Agents.Models.Installation;

public sealed record AgentReadiness(
    AgentId Agent,
    AgentReadinessState State,
    AgentReadinessStep? FailedStep,
    string Message,
    string? ExecutablePath,
    string? Version,
    AgentLogin? Login,
    IReadOnlyList<AgentReadinessWarning> Warnings,
    DateTimeOffset CheckedAt)
{
    public bool IsUsable => State != AgentReadinessState.NotReady;
}
