using System.Text;
using System.Text.Json;
using Laneforge.Agents.Claude.Protocol.Content;
using Laneforge.Agents.Common.Json;

namespace Laneforge.Agents.Claude.Parsing;

internal static class ClaudeContent
{
    public const string SyntheticModel = "<synthetic>";

    public static void Assistant(ClaudeApiMessage? message, bool isApiError, ClaudeMedia media, List<AgentEvent> events)
    {
        if (message?.Content?.Blocks is not { } blocks)
        {
            return;
        }

        foreach (var block in blocks)
        {
            switch (block)
            {
                case ClaudeTextBlock { Text: { } text }:
                    events.Add(isApiError ? new ErrorRaised(Detail: text) : new TextReceived(text, media.Mentioned(text)));
                    break;
                case ClaudeThinkingBlock { Thinking: { Length: > 0 } thinking }:
                    events.Add(new ThinkingReceived(thinking));
                    break;
                case ClaudeToolUseBlock toolUse:
                    ToolUse(toolUse, media, events);
                    break;
            }
        }
    }

    public static void ToolResults(ClaudeApiMessage? message, JsonElement toolUseResult, ClaudeMedia media, List<AgentEvent> events)
    {
        if (message?.Content?.Blocks is not { } blocks)
        {
            return;
        }

        var count = 0;
        foreach (var block in blocks)
        {
            if (block is ClaudeToolResultBlock)
            {
                count++;
            }
        }

        var single = count == 1;
        var resultData = single ? ClaudeToolResultData.From(toolUseResult) : null;
        foreach (var block in blocks)
        {
            if (block is ClaudeToolResultBlock result)
            {
                events.Add(new ToolFinished(
                    result.ToolUseId ?? string.Empty,
                    ReadToolResultText(result.Content),
                    result.IsError == true,
                    resultData,
                    media.ToolResult(result, toolUseResult, single)));
            }
        }
    }

    public static AgentUsage? Usage(ClaudeApiMessage? message, DateTimeOffset? occurredAt, string? branch)
    {
        if (message?.Usage is not { } usage || message.Model == SyntheticModel)
        {
            return null;
        }

        return new AgentUsage(
            message.Model,
            usage.InputTokens ?? 0,
            usage.CacheReadInputTokens ?? 0,
            usage.CacheCreationInputTokens ?? 0,
            usage.OutputTokens ?? 0,
            0,
            usage.CacheCreation?.OneHourInputTokens ?? 0,
            ContextTokens(usage),
            null,
            message.Id,
            occurredAt,
            branch);
    }

    public static long ContextTokens(ClaudeUsage usage) =>
        (usage.InputTokens ?? 0) + (usage.CacheReadInputTokens ?? 0) + (usage.CacheCreationInputTokens ?? 0);

    private static void ToolUse(ClaudeToolUseBlock toolUse, ClaudeMedia media, List<AgentEvent> events)
    {
        var name = toolUse.Name ?? "unknown";
        var hasInput = toolUse.Input.ValueKind != JsonValueKind.Undefined;
        var filePath = hasInput ? FilePath(name, toolUse.Input) : null;
        media.RememberToolUse(toolUse.Id, name, filePath, toolUse.Input);
        var id = toolUse.Id ?? string.Empty;
        events.Add(new ToolStarted(new AgentToolCall(
            id,
            name,
            ClaudeToolCategories.Of(name),
            hasInput ? toolUse.Input.GetRawText() : null,
            filePath)));
        if (filePath is { Length: > 0 } && ClaudeToolCategories.IsFileWrite(name))
        {
            events.Add(new FileChanged(filePath, toolUse.Id));
        }
    }

    private static string? FilePath(string toolName, JsonElement input)
    {
        if (!JsonElementReader.TryRead(input, ClaudeJsonContext.Default.ClaudeFileToolInput, out var fileInput))
        {
            return null;
        }

        return toolName == "NotebookEdit" ? fileInput.NotebookPath : fileInput.FilePath;
    }

    private static string? ReadToolResultText(ClaudeToolResultContent? content)
    {
        if (content is null)
        {
            return null;
        }

        if (content.Parts is not { } parts)
        {
            return content.Text;
        }

        string? single = null;
        StringBuilder? text = null;
        foreach (var part in parts)
        {
            if (part.Text is not { } partText)
            {
                continue;
            }

            if (single is null && text is null)
            {
                single = partText;
                continue;
            }

            text ??= new StringBuilder(single);
            single = null;
            text.Append('\n').Append(partText);
        }

        return text?.ToString() ?? single ?? string.Empty;
    }
}
