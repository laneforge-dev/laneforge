namespace Laneforge.Agents.Models.Observed;

public sealed record ObservedChunk(
    string? ExternalSessionId,
    string? Cwd,
    string? Title,
    string? Branch,
    double? TotalCostUsd,
    IReadOnlyList<AgentEvent> Events,
    ObservedTurn Turn,
    bool Restarted,
    bool HasMore,
    ObservedCursor Next);
