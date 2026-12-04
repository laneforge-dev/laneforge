namespace Laneforge.Contracts.Features.Agents.Models;

public sealed record AgentSessionContract(
    Guid Id,
    AgentSessionKindContract Kind,
    AgentVendorContract Vendor,
    Guid? RepositoryId,
    Guid? LaneId,
    string? ExternalSessionId,
    string Cwd,
    string? Mode,
    AgentSessionStatusContract Status,
    string? Title,
    double? TotalCostUsd,
    bool CostEstimated,
    bool ConciseResponses,
    bool CompactCommandOutput,
    bool IsLive,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    bool IsConnected,
    IReadOnlyList<QueuedAgentMessageContract> QueuedMessages,
    DateTimeOffset? ArchivedAt,
    AgentVerificationContract? LastVerification);
