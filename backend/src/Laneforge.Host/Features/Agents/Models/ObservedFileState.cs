namespace Laneforge.Host.Features.Agents.Models;

internal sealed record ObservedFileState(
    long Length,
    DateTime LastWriteUtc,
    Guid? SessionId,
    AgentSessionStatus? Status,
    string? LastUsageMessageId = null,
    bool Importing = false,
    bool TurnEnded = false,
    bool Settled = false);
