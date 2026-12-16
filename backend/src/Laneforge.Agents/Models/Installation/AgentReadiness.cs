namespace Laneforge.Agents.Models.Installation;

public sealed record AgentReadiness(
    AgentId Agent,
    AgentReadinessState State,
    AgentReadinessStep? FailedStep,
    DisplayText Message,
    string? ExecutablePath,
    string? Version,
    AgentLogin? Login,
    IReadOnlyList<AgentReadinessWarning> Warnings,
    DateTimeOffset CheckedAt)
{
    public AgentHookInstallState? Hooks { get; init; }

    public bool IsUsable => State != AgentReadinessState.NotReady;
}
