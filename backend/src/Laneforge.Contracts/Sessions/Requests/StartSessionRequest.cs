namespace Laneforge.Contracts.Sessions.Requests;

public sealed record StartSessionRequest(
    string? AgentId,
    Guid LaneId,
    string? Prompt,
    string? Mode,
    bool? ConciseResponses,
    bool? CompactCommandOutput,
    IReadOnlyList<Guid>? AttachmentIds);
