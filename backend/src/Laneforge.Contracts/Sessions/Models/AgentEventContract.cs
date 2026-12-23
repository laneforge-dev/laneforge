using Laneforge.Contracts.Media.Models;

namespace Laneforge.Contracts.Sessions.Models;

public sealed record AgentEventContract(
    Guid SessionId,
    long Sequence,
    AgentEventKindContract Kind,
    DateTimeOffset CreatedAt,
    string? Text,
    string? ToolName,
    string? ToolUseId,
    string? ToolInput,
    string? FilePath,
    AgentSessionStatusContract? Status,
    string? ExternalSessionId,
    double? CostUsd,
    double? TotalCostUsd,
    long? InputTokens,
    long? OutputTokens,
    bool IsError,
    AgentUsageContract? Usage,
    CostSourceContract? CostSource,
    string? ToolResultData,
    IReadOnlyList<AgentAttachmentContract> Attachments,
    IReadOnlyList<AgentMediaReferenceContract> Media,
    string? ErrorCode = null,
    IReadOnlyDictionary<string, string>? Values = null,
    PendingInputResolutionContract? InputResolution = null);
