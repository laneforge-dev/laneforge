using Laneforge.Contracts.Common;

namespace Laneforge.Contracts.AgentCatalog.Models;

public sealed record AgentReadinessContract(
    AgentReadinessStateContract State,
    AgentReadinessStepContract? FailedStep,
    DisplayTextContract Message,
    string? ExecutablePath,
    string? Version,
    IReadOnlyList<AgentReadinessWarningContract> Warnings,
    DateTimeOffset CheckedAt);
