using System.Text.Json;
using Laneforge.Agents.Models.Events;
using Laneforge.Agents.Models.PendingInputs;
using Laneforge.App.Sessions.Models;
using Laneforge.Contracts.Sessions.Models;

namespace Laneforge.App.Sessions.Mapping;

internal static class AgentEventMapper
{
    public static AgentEvent Read(AgentEventRecord record)
    {
        try
        {
            return JsonSerializer.Deserialize(record.Payload, AgentEventJsonContext.Default.AgentEvent) ?? new ErrorRaised("Unreadable event.");
        }
        catch (JsonException)
        {
            return new ErrorRaised("Unreadable event.");
        }
    }

    public static AgentEventContract ToContract(AgentEventRecord record) => ToContract(record, Read(record));

    public static AgentEventContract ToContract(AgentEventRecord record, AgentEvent agentEvent) => agentEvent switch
    {
        PromptSent prompt => Build(record, AgentEventKindContract.Prompt, prompt.Text) with { Attachments = AttachmentMapping.ToContracts(prompt.Attachments) },
        TextReceived text => Build(record, AgentEventKindContract.Text, text.Text),
        ThinkingReceived thinking => Build(record, AgentEventKindContract.Thinking, thinking.Text),
        ToolStarted started => Build(record, AgentEventKindContract.ToolUse, null) with
        {
            ToolName = started.Call.Name,
            ToolUseId = started.Call.ToolUseId,
            ToolInput = started.Call.Input,
            FilePath = started.Call.FilePath
        },
        ToolFinished finished => Build(record, AgentEventKindContract.ToolResult, finished.Text) with
        {
            ToolUseId = finished.ToolUseId,
            IsError = finished.IsError,
            ToolResultData = finished.ResultData
        },
        FileChanged changed => Build(record, AgentEventKindContract.FileChange, null) with { FilePath = changed.FilePath, ToolUseId = changed.ToolUseId },
        StatusChanged status => Build(record, AgentEventKindContract.Status, status.Text) with
        {
            Status = SessionStatusMapping.From(status.Status),
            ExternalSessionId = status.ExternalSessionId
        },
        UsageReported usage => Build(record, AgentEventKindContract.Usage, null) with
        {
            CostUsd = usage.Cost.TurnUsd,
            TotalCostUsd = usage.Cost.TotalUsd,
            InputTokens = usage.Usage.InputTokens,
            OutputTokens = usage.Usage.OutputTokens,
            Usage = new AgentUsageContract(
                usage.Usage.Model,
                usage.Usage.InputTokens,
                usage.Usage.CachedInputTokens,
                usage.Usage.CacheWriteTokens,
                usage.Usage.OutputTokens,
                usage.Usage.ReasoningTokens,
                usage.Usage.ContextTokens,
                usage.Usage.ContextWindow,
                usage.Usage.OccurredAt),
            CostSource = usage.Cost.Source == AgentCostSource.Estimated ? CostSourceContract.Estimated : CostSourceContract.Reported
        },
        ErrorRaised error => Build(record, AgentEventKindContract.Error, error.Text) with { IsError = true },
        RetryScheduled retry => Build(record, AgentEventKindContract.Retry, retry.Text),
        InputRequested requested => Build(record, AgentEventKindContract.InputRequested, requested.Request.Title) with
        {
            ToolName = requested.Request.ToolName,
            ToolUseId = requested.Request.ToolUseId,
            ToolInput = requested.Request.ToolInput
        },
        InputClosed closed => Build(record, closed.Status is PendingInputStatus.Answered or PendingInputStatus.AnsweredElsewhere
            ? AgentEventKindContract.InputResolved
            : AgentEventKindContract.InputCancelled, null),
        SessionCleared => Build(record, AgentEventKindContract.Cleared, null),
        ModeChanged mode => Build(record, AgentEventKindContract.ModeChanged, mode.Mode),
        _ => Build(record, AgentEventKindContract.Status, null)
    };

    private static AgentEventContract Build(AgentEventRecord record, AgentEventKindContract kind, string? text) =>
        new(record.SessionId, record.Sequence, kind, record.CreatedAt, text, null, null, null, null, null, null, null, null, null, null, false, null, null, null, [], []);
}
