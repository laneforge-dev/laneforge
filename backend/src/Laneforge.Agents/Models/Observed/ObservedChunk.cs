namespace Laneforge.Agents.Models.Observed;

public sealed record ObservedChunk(
    string? ExternalSessionId,
    string? Cwd,
    string? Title,
    string? Branch,
    double? TotalCostUsd,
    IReadOnlyList<AgentEvent> Events,
    bool TurnCompleted,
    bool Restarted,
    bool HasMore,
    ObservedCursor Next);
