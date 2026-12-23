using System.Text;
using System.Text.Json;
using Laneforge.Agents.Codex.Protocol.Items;
using Laneforge.Agents.Common.Media;

namespace Laneforge.Agents.Codex.Parsing;

internal static class CodexToolEvents
{
    public static void Item(CodexThreadItem item, AgentMediaScanner media, List<AgentEvent> events)
    {
        var id = item.Id ?? string.Empty;
        switch (item)
        {
            case AgentMessageItem { Text: { } text }:
                events.Add(new TextReceived(text, media.Mentioned(text)));
                break;
            case ImageViewItem imageView:
                events.Add(Started(id, "imageView", CodexToolData.PathInput(imageView.Path), imageView.Path));
                events.Add(new ToolFinished(id, null, false, null, media.ImageFile(imageView.Path, AgentMediaSources.Tool) is { } viewed ? [viewed] : []));
                break;
            case ImageGenerationItem generation:
                var status = CodexImageGeneration.Status(generation.Status);
                events.Add(CodexImageGeneration.ToolUse(id, status, generation.RevisedPrompt, generation.Failure));
                events.Add(CodexImageGeneration.ToolResult(id, status, generation.RevisedPrompt, generation.Failure, generation.SavedPath, generation.Result, media));
                break;
            case ReasoningItem reasoning:
                if ((Join(reasoning.Summary) ?? Join(reasoning.Content)) is { } thinking)
                {
                    events.Add(new ThinkingReceived(thinking));
                }

                break;
            case CommandExecutionItem command:
                events.Add(CommandStarted(id, command));
                events.Add(new ToolFinished(
                    id,
                    command.AggregatedOutput,
                    command.Status is "failed" or "declined" || command.ExitCode is not (null or 0),
                    CodexToolData.CommandResult(command.ExitCode, command.DurationMs, command.CommandActions),
                    []));
                break;
            case FileChangeItem fileChange:
                FileChanges(fileChange, id, media, events);
                break;
            case CodexToolCallItem toolCall:
                ToolCall(toolCall, id, events);
                break;
            case WebSearchItem webSearch:
                events.Add(Started(id, "webSearch", CodexToolData.WebSearchInput(webSearch.Query, webSearch.Action), null));
                if (webSearch.Results.ValueKind == JsonValueKind.Array && webSearch.Results.GetArrayLength() > 0)
                {
                    events.Add(new ToolFinished(id, webSearch.Results.GetRawText(), false, null, []));
                }

                break;
        }
    }

    public static ToolStarted CommandStarted(string id, CommandExecutionItem command) =>
        Started(id, "commandExecution", CodexToolData.CommandInput(command.Command ?? string.Empty), null);

    public static ToolStarted Started(string id, string name, string? input, string? filePath) =>
        new(new AgentToolCall(id, name, CodexToolCategories.Of(name), input, filePath));

    private static void ToolCall(CodexToolCallItem toolCall, string id, List<AgentEvent> events)
    {
        var tool = toolCall.Tool ?? "tool";
        var isFailed = toolCall.Status is "failed" or "declined" || toolCall.Error.ValueKind is not (JsonValueKind.Undefined or JsonValueKind.Null);
        var name = toolCall is McpToolCallItem mcp ? CodexToolData.McpName(mcp.Server, tool) : tool;
        events.Add(Started(id, name, toolCall.Arguments.ValueKind == JsonValueKind.Undefined ? null : toolCall.Arguments.GetRawText(), null));
        events.Add(new ToolFinished(
            id,
            CodexToolData.RawText(toolCall.Result) ?? CodexToolData.RawText(toolCall.ContentItems) ?? CodexToolData.RawText(toolCall.Error),
            isFailed,
            CodexToolData.DurationResult(toolCall.DurationMs),
            isFailed ? [] : ToolCallMedia(toolCall, tool)));
    }

    private static IReadOnlyList<AgentMediaCapture> ToolCallMedia(CodexToolCallItem toolCall, string tool)
    {
        if (toolCall is McpToolCallItem mcp && SharedMediaResults.IsShareFileTool(mcp.Server, tool))
        {
            return SharedMediaResults.Capture(toolCall.Result, SharedMediaResults.PathArgument(toolCall.Arguments)) is { } shared ? [shared] : [];
        }

        var fromResult = ToolContentImages.From(toolCall.Result);
        return fromResult.Count > 0 ? fromResult : ToolContentImages.From(toolCall.ContentItems);
    }

    private static void FileChanges(FileChangeItem item, string id, AgentMediaScanner media, List<AgentEvent> events)
    {
        var hasChanges = item.Changes.ValueKind == JsonValueKind.Array;
        var changes = hasChanges ? ReadChanges(item.Changes) : [];
        var firstPath = changes.Count > 0 ? changes[0].Path : null;
        events.Add(Started(id, "fileChange", hasChanges ? item.Changes.GetRawText() : null, firstPath));
        var failed = item.Status is "failed" or "declined";
        List<AgentMediaCapture>? written = null;
        foreach (var change in changes)
        {
            if (change.Path is not { Length: > 0 } path)
            {
                continue;
            }

            events.Add(new FileChanged(path, id));
            if (!failed)
            {
                foreach (var capture in CodexToolData.Written(media, change.Kind?.Type, path, change.Kind?.MovePath))
                {
                    (written ??= []).Add(capture);
                }
            }
        }

        if (failed)
        {
            events.Add(new ToolFinished(id, item.Status, true, null, []));
        }
        else if (hasChanges)
        {
            events.Add(new ToolFinished(id, null, false, null, written is null ? [] : written));
        }
    }

    private static IReadOnlyList<Protocol.Items.FileChange> ReadChanges(JsonElement changes)
    {
        try
        {
            return changes.Deserialize(CodexJsonContext.Default.IReadOnlyListFileChange) ?? [];
        }
        catch (JsonException)
        {
            return [];
        }
    }

    private static string? Join(IReadOnlyList<string?>? parts)
    {
        if (parts is null)
        {
            return null;
        }

        StringBuilder? text = null;
        foreach (var part in parts)
        {
            if (part is not { Length: > 0 })
            {
                continue;
            }

            text ??= new StringBuilder();
            if (text.Length > 0)
            {
                text.Append('\n');
            }

            text.Append(part);
        }

        return text?.ToString();
    }
}
