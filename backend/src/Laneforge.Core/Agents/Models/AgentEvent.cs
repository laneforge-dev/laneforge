using System.Text.Json.Serialization;
using Laneforge.Core.Agents.UsageLimits;
using Laneforge.Core.Attachments.Models;
using Laneforge.Core.Media.Models;

namespace Laneforge.Core.Agents.Models;

internal sealed record AgentEvent(
    AgentEventKind Kind,
    string? Text = null,
    string? ToolName = null,
    string? ToolUseId = null,
    string? ToolInput = null,
    string? FilePath = null,
    AgentSessionStatus? Status = null,
    string? ExternalSessionId = null,
    double? CostUsd = null,
    double? TotalCostUsd = null,
    long? InputTokens = null,
    long? OutputTokens = null,
    bool IsError = false,
    AgentUsage? Usage = null,
    CostSource? CostSource = null,
    string? RequestId = null,
    PendingInputRequest? InputRequest = null,
    string? ToolResultData = null,
    UsageLimitReading? UsageLimits = null,
    IReadOnlyList<AttachmentReference>? Attachments = null,
    IReadOnlyList<MediaReference>? Media = null,
    [property: JsonIgnore] IReadOnlyList<MediaCapture>? MediaCaptures = null);
