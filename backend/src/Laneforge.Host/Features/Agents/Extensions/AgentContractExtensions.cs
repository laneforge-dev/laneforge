using System.Diagnostics;
using System.Text.Json;
using Laneforge.Core.Agents.Json;
using Laneforge.Core.Attachments;
using Laneforge.Core.Attachments.Models;
using Laneforge.Host.Features.LiveSessions.Extensions;
using Laneforge.Host.Features.LiveSessions.Services;
using Laneforge.Host.Features.Media.Extensions;

namespace Laneforge.Host.Features.Agents.Extensions;

internal static class AgentContractExtensions
{
    extension(AgentSession session)
    {
        internal AgentSessionContract ToContract(bool isLive, LiveSessionRegistry liveSessions) =>
            new(
                session.Id,
                session.Kind == AgentSessionKind.Managed ? AgentSessionKindContract.Managed : AgentSessionKindContract.Observed,
                session.Vendor.ToContract(),
                session.RepositoryId,
                session.LaneId,
                session.ExternalSessionId,
                session.Cwd,
                session.Mode,
                session.Status.ToContract(),
                session.Title,
                session.TotalCostUsd,
                session.CostEstimated,
                session.ConciseResponses,
                session.CompactCommandOutput,
                isLive,
                session.CreatedAt,
                session.UpdatedAt,
                liveSessions.IsConnected(session.Vendor, session.ExternalSessionId),
                [
                    .. liveSessions.Queued(session.Vendor, session.ExternalSessionId)
                        .Select(message => message.ToContract(LiveMessageState.Queued, message.CreatedAt))
                ],
                session.ArchivedAt,
                session is { LastVerificationCommand: { } command, LastVerificationPassed: { } passed, LastVerificationAt: { } finishedAt }
                    ? new AgentVerificationContract(command, passed, finishedAt)
                    : null,
                session.Revision,
                session.LastResponseSequence,
                session.ReviewedSequence,
                session.LaneDeletionId is not null);
    }

    extension(AgentEventRecord record)
    {
        internal AgentEventContract ToContract()
        {
            var agentEvent = JsonSerializer.Deserialize(record.Payload, AgentEventJsonContext.Default.AgentEvent)
                             ?? new AgentEvent(AgentEventKind.Error, Text: "Unreadable event.", IsError: true);
            var (text, attachments) = agentEvent is { Kind: AgentEventKind.Prompt, Attachments: null, Text: { } promptText }
                ? AttachmentPromptText.Parse(promptText)
                : (agentEvent.Text, agentEvent.Attachments ?? []);
            return new AgentEventContract(
                record.SessionId,
                record.Sequence,
                agentEvent.Kind.ToContract(),
                record.CreatedAt,
                text,
                agentEvent.ToolName,
                agentEvent.ToolUseId,
                agentEvent.ToolInput,
                agentEvent.FilePath,
                agentEvent.Status?.ToContract(),
                agentEvent.ExternalSessionId,
                agentEvent.CostUsd,
                agentEvent.TotalCostUsd,
                agentEvent.InputTokens,
                agentEvent.OutputTokens,
                agentEvent.IsError,
                agentEvent.Usage?.ToContract(),
                agentEvent.CostSource switch
                {
                    CostSource.Reported => CostSourceContract.Reported,
                    CostSource.Estimated => CostSourceContract.Estimated,
                    _ => null
                },
                agentEvent.ToolResultData,
                [.. attachments.Select(attachment => attachment.ToContract())],
                [.. (agentEvent.Media ?? []).Select(media => media.ToContract())]);
        }
    }

    extension(AttachmentReference attachment)
    {
        internal AgentAttachmentContract ToContract() =>
            new(
                attachment.Id,
                attachment.Name,
                attachment.MediaType,
                attachment.SizeBytes,
                AttachmentMediaTypes.IsNativeImage(attachment.MediaType) ? AgentAttachmentKindContract.Image : AgentAttachmentKindContract.File,
                attachment.Delivery == AttachmentDelivery.Native ? AgentAttachmentDeliveryContract.Native : AgentAttachmentDeliveryContract.Path);
    }

    extension(AgentUsage usage)
    {
        internal AgentUsageContract ToContract() =>
            new(
                usage.Model,
                usage.InputTokens,
                usage.CachedInputTokens,
                usage.CacheWriteTokens,
                usage.OutputTokens,
                usage.ReasoningTokens,
                usage.ContextTokens,
                usage.ContextWindow,
                usage.OccurredAt);
    }

    extension(AgentVendor vendor)
    {
        internal AgentVendorContract ToContract() => vendor switch
        {
            AgentVendor.ClaudeCode => AgentVendorContract.ClaudeCode,
            AgentVendor.Codex => AgentVendorContract.Codex,
            _ => throw new UnreachableException()
        };
    }

    extension(AgentVendorContract vendor)
    {
        internal AgentVendor ToVendor() => vendor switch
        {
            AgentVendorContract.ClaudeCode => AgentVendor.ClaudeCode,
            AgentVendorContract.Codex => AgentVendor.Codex,
            _ => throw new UnreachableException()
        };
    }

    extension(AgentSessionStatus status)
    {
        private AgentSessionStatusContract ToContract() => status switch
        {
            AgentSessionStatus.Starting => AgentSessionStatusContract.Starting,
            AgentSessionStatus.Running => AgentSessionStatusContract.Running,
            AgentSessionStatus.Idle => AgentSessionStatusContract.Idle,
            AgentSessionStatus.Stopped => AgentSessionStatusContract.Stopped,
            AgentSessionStatus.Failed => AgentSessionStatusContract.Failed,
            AgentSessionStatus.Resumable => AgentSessionStatusContract.Resumable,
            _ => throw new UnreachableException()
        };
    }

    extension(AgentEventKind kind)
    {
        private AgentEventKindContract ToContract() => kind switch
        {
            AgentEventKind.Prompt => AgentEventKindContract.Prompt,
            AgentEventKind.Text => AgentEventKindContract.Text,
            AgentEventKind.Thinking => AgentEventKindContract.Thinking,
            AgentEventKind.ToolUse => AgentEventKindContract.ToolUse,
            AgentEventKind.ToolResult => AgentEventKindContract.ToolResult,
            AgentEventKind.FileChange => AgentEventKindContract.FileChange,
            AgentEventKind.Status => AgentEventKindContract.Status,
            AgentEventKind.Usage => AgentEventKindContract.Usage,
            AgentEventKind.Error => AgentEventKindContract.Error,
            AgentEventKind.Cleared => AgentEventKindContract.Cleared,
            AgentEventKind.ModeChanged => AgentEventKindContract.ModeChanged,
            AgentEventKind.Retry => AgentEventKindContract.Retry,
            AgentEventKind.InputRequested => AgentEventKindContract.InputRequested,
            AgentEventKind.InputCancelled => AgentEventKindContract.InputCancelled,
            AgentEventKind.InputResolved => AgentEventKindContract.InputResolved,
            _ => throw new UnreachableException()
        };
    }
}
