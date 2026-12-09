using System.Text;
using System.Text.Json;
using Laneforge.Core.Agents.Codex.Protocol.Items;
using Laneforge.Core.Agents.Codex.Protocol.Notifications;
using Laneforge.Core.Agents.Json;
using Laneforge.Core.Agents.Media;
using Laneforge.Core.Media.Models;

namespace Laneforge.Core.Agents.Codex;

internal sealed class CodexEventParser(AgentMediaScanner? media = null)
{
    private readonly HashSet<string> _startedImageGenerations = new(StringComparer.Ordinal);
    private TokenUsageBreakdown? _turnStartTotal;
    private TokenUsageBreakdown? _latestTotal;
    private long? _contextTokens;
    private long? _contextWindow;

    public string? ThreadId { get; set; }

    public string? Model { get; set; }

    public string? ActiveTurnId { get; private set; }

    public AgentMediaScanner Media { get; } = media ?? new AgentMediaScanner();

    private static CodexJsonContext Context => CodexJsonContext.Default;

    public IReadOnlyList<AgentEvent> Parse(string method, JsonElement parameters) => method switch
    {
        "turn/started" => TurnStarted(JsonLine.TryRead(parameters, Context.TurnStartedNotification)),
        "item/started" => ItemStarted(JsonLine.TryRead(parameters, Context.ItemStartedNotification)?.Item),
        "item/completed" => JsonLine.TryRead(parameters, Context.ItemCompletedNotification)?.Item is { } item ? ItemCompleted(item) : [],
        "thread/tokenUsage/updated" => TokenUsageUpdated(JsonLine.TryRead(parameters, Context.ThreadTokenUsageUpdatedNotification)),
        "turn/completed" => TurnCompleted(JsonLine.TryRead(parameters, Context.TurnCompletedNotification)),
        "error" => ErrorNotification(JsonLine.TryRead(parameters, Context.ErrorNotification)),
        "account/rateLimits/updated" => RateLimitsUpdated(JsonLine.TryRead(parameters, Context.RateLimitsUpdatedNotification)),
        _ => []
    };

    private static List<AgentEvent> RateLimitsUpdated(RateLimitsUpdatedNotification? notification) =>
        CodexRateLimitsMapper.FromUpdate(notification?.RateLimits) is { } reading
            ? [new AgentEvent(AgentEventKind.UsageLimits, UsageLimits: reading)]
            : [];

    private List<AgentEvent> TurnStarted(TurnStartedNotification? notification)
    {
        ActiveTurnId = notification?.Turn?.Id;
        _turnStartTotal = _latestTotal;
        return [new AgentEvent(AgentEventKind.Status, Status: AgentSessionStatus.Running, ExternalSessionId: ThreadId)];
    }

    private List<AgentEvent> ItemStarted(CodexThreadItem? item)
    {
        if (item is not ImageGenerationItem { Id: { Length: > 0 } id } generation)
        {
            return [];
        }

        if (_startedImageGenerations.Count > 256)
        {
            _startedImageGenerations.Clear();
        }

        _startedImageGenerations.Add(id);
        return [CodexImageGeneration.ToolUse(id, CodexImageGeneration.InProgress, generation.RevisedPrompt)];
    }

    private List<AgentEvent> ItemCompleted(CodexThreadItem item)
    {
        var events = Item(item, Media);
        if (item is ImageGenerationItem { Id: { Length: > 0 } id } && _startedImageGenerations.Remove(id))
        {
            events.RemoveAll(agentEvent => agentEvent.Kind == AgentEventKind.ToolUse);
        }

        return events;
    }

    public static List<AgentEvent> Item(CodexThreadItem item, AgentMediaScanner? media = null)
    {
        var id = item.Id;
        switch (item)
        {
            case AgentMessageItem { Text: { } text }:
                return [new AgentEvent(AgentEventKind.Text, Text: text, MediaCaptures: media?.Mentioned(text))];
            case ImageViewItem imageView:
                return
                [
                    new AgentEvent(AgentEventKind.ToolUse, ToolName: "imageView", ToolUseId: id, ToolInput: CodexToolData.PathInput(imageView.Path)),
                    new AgentEvent(
                        AgentEventKind.ToolResult,
                        ToolUseId: id,
                        MediaCaptures: (media ?? new AgentMediaScanner()).ImageFile(imageView.Path, MediaSources.Tool) is { } viewed ? [viewed] : null)
                ];
            case ImageGenerationItem generation:
                var status = CodexImageGeneration.Status(generation.Status);
                return
                [
                    CodexImageGeneration.ToolUse(id, status, generation.RevisedPrompt, generation.Failure),
                    CodexImageGeneration.ToolResult(id, status, generation.RevisedPrompt, generation.Failure, generation.SavedPath, generation.Result, media)
                ];
            case ReasoningItem reasoning:
                return (Join(reasoning.Summary) ?? Join(reasoning.Content)) is { } thinking
                    ? [new AgentEvent(AgentEventKind.Thinking, Text: thinking)]
                    : [];
            case CommandExecutionItem command:
                return
                [
                    new AgentEvent(
                        AgentEventKind.ToolUse,
                        ToolName: "commandExecution",
                        ToolUseId: id,
                        ToolInput: CodexMessages.CommandJson(command.Command ?? string.Empty)),
                    new AgentEvent(
                        AgentEventKind.ToolResult,
                        Text: command.AggregatedOutput,
                        ToolUseId: id,
                        IsError: command.Status is "failed" or "declined" || command.ExitCode is not (null or 0),
                        ToolResultData: CodexToolData.CommandResult(command.ExitCode, command.DurationMs, command.CommandActions))
                ];
            case FileChangeItem fileChange:
                return [.. FileChangeEvents(fileChange, id, media)];
            case CodexToolCallItem toolCall:
                var tool = toolCall.Tool ?? "tool";
                var isFailed = toolCall.Status is "failed" or "declined"
                               || toolCall.Error.ValueKind is not (JsonValueKind.Undefined or JsonValueKind.Null);
                return
                [
                    new AgentEvent(
                        AgentEventKind.ToolUse,
                        ToolName: toolCall is McpToolCallItem mcp ? CodexToolData.McpName(mcp.Server, tool) : tool,
                        ToolUseId: id,
                        ToolInput: toolCall.Arguments.ValueKind == JsonValueKind.Undefined ? null : toolCall.Arguments.GetRawText()),
                    new AgentEvent(
                        AgentEventKind.ToolResult,
                        Text: CodexToolData.RawText(toolCall.Result)
                              ?? CodexToolData.RawText(toolCall.ContentItems)
                              ?? CodexToolData.RawText(toolCall.Error),
                        ToolUseId: id,
                        IsError: isFailed,
                        ToolResultData: CodexToolData.DurationResult(toolCall.DurationMs),
                        MediaCaptures: isFailed ? null : ToolCallMedia(toolCall, tool))
                ];
            case WebSearchItem webSearch:
                return [.. WebSearchEvents(webSearch, id)];
            default:
                return [];
        }
    }

    private static IEnumerable<AgentEvent> WebSearchEvents(WebSearchItem item, string? id)
    {
        yield return new AgentEvent(
            AgentEventKind.ToolUse,
            ToolName: "webSearch",
            ToolUseId: id,
            ToolInput: CodexToolData.WebSearchInput(item.Query, item.Action),
            Text: item.Query);

        if (item.Results.ValueKind == JsonValueKind.Array && item.Results.GetArrayLength() > 0)
        {
            yield return new AgentEvent(AgentEventKind.ToolResult, Text: item.Results.GetRawText(), ToolUseId: id);
        }
    }

    private static IReadOnlyList<MediaCapture>? ToolCallMedia(CodexToolCallItem toolCall, string tool)
    {
        if (toolCall is McpToolCallItem mcp && SharedMediaResults.IsCodexShareFile(mcp.Server, tool))
        {
            return SharedMediaResults.Capture(toolCall.Result, SharedMediaResults.PathArgument(toolCall.Arguments)) is { } shared ? [shared] : null;
        }

        return ToolContentImages.From(toolCall.Result) ?? ToolContentImages.From(toolCall.ContentItems);
    }

    private static IEnumerable<AgentEvent> FileChangeEvents(FileChangeItem item, string? id, AgentMediaScanner? media)
    {
        var hasChanges = item.Changes.ValueKind == JsonValueKind.Array;
        yield return new AgentEvent(
            AgentEventKind.ToolUse,
            ToolName: "fileChange",
            ToolUseId: id,
            ToolInput: hasChanges ? item.Changes.GetRawText() : null);

        if (!hasChanges)
        {
            yield break;
        }

        foreach (var change in ReadChanges(item.Changes))
        {
            if (change.Path is { Length: > 0 } path)
            {
                yield return new AgentEvent(
                    AgentEventKind.FileChange,
                    ToolName: "fileChange",
                    ToolUseId: id,
                    FilePath: path,
                    MediaCaptures: item.Status is "failed" or "declined" ? null : CodexToolData.Written(media, change.Kind?.Type, path, change.Kind?.MovePath));
            }
        }

        if (item.Status is "failed" or "declined")
        {
            yield return new AgentEvent(AgentEventKind.ToolResult, Text: item.Status, ToolUseId: id, IsError: true);
        }
    }

    private static IReadOnlyList<FileChange> ReadChanges(JsonElement changes)
    {
        try
        {
            return changes.Deserialize(Context.IReadOnlyListFileChange) ?? [];
        }
        catch (JsonException)
        {
            return [];
        }
    }

    private List<AgentEvent> TokenUsageUpdated(ThreadTokenUsageUpdatedNotification? notification)
    {
        if (notification?.TokenUsage is { } tokenUsage)
        {
            _latestTotal = tokenUsage.Total ?? _latestTotal;
            _contextTokens = tokenUsage.Last?.InputTokens ?? _contextTokens;
            _contextWindow = tokenUsage.ModelContextWindow ?? _contextWindow;
        }

        return [];
    }

    private List<AgentEvent> TurnCompleted(TurnCompletedNotification? notification)
    {
        ActiveTurnId = null;
        List<AgentEvent> events = [];

        if (_latestTotal is { } total)
        {
            var usage = CodexUsage.FromCumulative(Model, total, _turnStartTotal, _contextTokens, _contextWindow, null);
            events.Add(new AgentEvent(
                AgentEventKind.Usage,
                InputTokens: usage.InputTokens + usage.CachedInputTokens,
                OutputTokens: usage.OutputTokens,
                Usage: usage));
        }
        else
        {
            events.Add(new AgentEvent(AgentEventKind.Usage));
        }

        if (notification?.Turn is { Status: "failed" } turn)
        {
            events.Add(new AgentEvent(AgentEventKind.Error, Text: turn.Error?.Message ?? "The turn failed.", IsError: true));
        }

        events.Add(new AgentEvent(AgentEventKind.Status, Status: AgentSessionStatus.Idle, ExternalSessionId: ThreadId));
        return events;
    }

    private static List<AgentEvent> ErrorNotification(ErrorNotification? notification)
    {
        var message = notification?.Error?.Message ?? "Codex reported an error.";
        var text = notification?.Error?.AdditionalDetails is { } details ? $"{message} {details}" : message;

        return notification?.WillRetry == true
            ? [new AgentEvent(AgentEventKind.Retry, Text: text)]
            : [new AgentEvent(AgentEventKind.Error, Text: text, IsError: true)];
    }

    private static string? Join(IReadOnlyList<string?>? parts)
    {
        if (parts is null)
        {
            return null;
        }

        StringBuilder text = new();
        foreach (var part in parts)
        {
            if (part is { Length: > 0 })
            {
                if (text.Length > 0)
                {
                    text.Append('\n');
                }

                text.Append(part);
            }
        }

        return text.Length > 0 ? text.ToString() : null;
    }
}
