using Laneforge.Agents.Models.Events;
using Laneforge.Agents.Models.PendingInputs;
using Laneforge.App.Sessions.Models;
using Laneforge.App.Sessions.Persistence;
using Laneforge.Contracts.Sessions.Models;

namespace Laneforge.App.Mappers;

internal static partial class Mapper
{
    public static AgentEventContract Map(AgentEventRecord record) => Map(record, AgentEventQueries.ReadEvent(record));

    public static AgentEventContract Map(AgentEventRecord record, AgentEvent agentEvent) => agentEvent switch
    {
        PromptSent prompt => BuildEvent(record, AgentEventKindContract.Prompt, prompt.Text) with { Attachments = Map(prompt.Attachments) },
        TextReceived text => BuildEvent(record, AgentEventKindContract.Text, text.Text),
        ThinkingReceived thinking => BuildEvent(record, AgentEventKindContract.Thinking, thinking.Text),
        ToolStarted started => BuildEvent(record, AgentEventKindContract.ToolUse, null) with
        {
            ToolName = started.Call.Name,
            ToolUseId = started.Call.ToolUseId,
            ToolInput = started.Call.Input,
            FilePath = started.Call.FilePath
        },
        ToolFinished finished => BuildEvent(record, AgentEventKindContract.ToolResult, finished.Text) with
        {
            ToolUseId = finished.ToolUseId,
            IsError = finished.IsError,
            ToolResultData = finished.ResultData
        },
        FileChanged changed => BuildEvent(record, AgentEventKindContract.FileChange, null) with { FilePath = changed.FilePath, ToolUseId = changed.ToolUseId },
        StatusChanged status => BuildEvent(record, AgentEventKindContract.Status, status.Text) with
        {
            Status = Map(status.Status),
            ExternalSessionId = status.ExternalSessionId
        },
        UsageReported usage => BuildEvent(record, AgentEventKindContract.Usage, null) with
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
                usage.Usage.OccurredAt,
                usage.Usage.SubstituteModel),
            CostSource = Map(usage.Cost.Source)
        },
        ErrorRaised error => BuildEvent(record, AgentEventKindContract.Error, error.Detail) with { IsError = true, ErrorCode = error.Code, Values = error.Values },
        RetryScheduled retry => BuildEvent(record, AgentEventKindContract.Retry, retry.Detail) with { ErrorCode = retry.Code, Values = retry.Values },
        InputRequested requested => BuildEvent(record, AgentEventKindContract.InputRequested, null) with
        {
            InputResolution = Map(PendingInputResolution.Of(requested.Request, null)),
            ToolName = requested.Request.ToolName,
            ToolUseId = requested.Request.ToolUseId,
            ToolInput = requested.Request.ToolInput
        },
        InputClosed closed => BuildEvent(record, closed.Status is PendingInputStatus.Answered or PendingInputStatus.AnsweredElsewhere
            ? AgentEventKindContract.InputResolved
            : AgentEventKindContract.InputCancelled, null) with { InputResolution = closed.Resolution is { } resolution ? Map(resolution) : null },
        SessionCleared => BuildEvent(record, AgentEventKindContract.Cleared, null),
        ModeChanged mode => BuildEvent(record, AgentEventKindContract.ModeChanged, mode.Mode),
        TurnInterrupted => BuildEvent(record, AgentEventKindContract.Interrupted, null),
        _ => BuildEvent(record, AgentEventKindContract.Status, null)
    };

    private static AgentEventContract BuildEvent(AgentEventRecord record, AgentEventKindContract kind, string? text) =>
        new(record.SessionId, record.Sequence, kind, record.CreatedAt, text, null, null, null, null, null, null, null, null, null, null, false, null, null, null, [], []);
}
