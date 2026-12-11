namespace Laneforge.Core.Agents.Observed.Models;

internal sealed record ObservedLogChunk(
    string? ExternalSessionId,
    string? Cwd,
    string? Title,
    double? TotalCostUsd,
    IReadOnlyList<AgentEvent> Events,
    bool TurnCompleted = false,
    string? Branch = null,
    ObservedTurnPhase? TurnPhase = null);
