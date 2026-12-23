using Laneforge.Contracts.Sessions.Models;

namespace Laneforge.Contracts.Sessions.Requests;

public sealed record StartSessionRequest(
    string? AgentId,
    Guid LaneId,
    string? Prompt,
    string? Mode,
    IReadOnlyList<Guid>? AttachmentIds,
    string? Model = null,
    string? Effort = null,
    AgentRunPurposeContract? Purpose = null);
