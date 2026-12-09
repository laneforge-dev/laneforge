using System.Text;
using System.Text.Json;
using Laneforge.Core.Agents.ClaudeCode.Protocol.Content;
using Laneforge.Core.Agents.Json;

namespace Laneforge.Core.Agents.ClaudeCode;

internal static class ClaudeCodeContent
{
    public static List<AgentEvent> Assistant(ClaudeApiMessage? message, bool isApiError, ClaudeCodeMedia? media = null)
    {
        if (message?.Content?.Blocks is not { } blocks)
        {
            return [];
        }

        List<AgentEvent> events = [];
        foreach (var block in blocks)
        {
            switch (block)
            {
                case ClaudeTextBlock { Text: { } text }:
                    events.Add(isApiError
                        ? new AgentEvent(AgentEventKind.Error, Text: text, IsError: true)
                        : new AgentEvent(AgentEventKind.Text, Text: text, MediaCaptures: media?.Mentioned(text)));
                    break;
                case ClaudeThinkingBlock { Thinking: { Length: > 0 } thinking }:
                    events.Add(new AgentEvent(AgentEventKind.Thinking, Text: thinking));
                    break;
                case ClaudeToolUseBlock toolUse:
                    events.AddRange(ToolUse(toolUse, media));
                    break;
            }
        }

        return events;
    }

    public static List<AgentEvent> ToolResults(ClaudeApiMessage? message, JsonElement toolUseResult, ClaudeCodeMedia? media = null)
    {
        if (message?.Content?.Blocks is not { } blocks)
        {
            return [];
        }

        var results = blocks.OfType<ClaudeToolResultBlock>().ToList();
        var resultData = results.Count == 1 ? ClaudeToolResultData.From(toolUseResult) : null;
        return
        [
            .. results.Select(result => new AgentEvent(
                AgentEventKind.ToolResult,
                Text: ReadToolResultText(result.Content),
                ToolUseId: result.ToolUseId,
                IsError: result.IsError == true,
                ToolResultData: resultData,
                MediaCaptures: media?.ToolResult(result, toolUseResult, results.Count == 1)))
        ];
    }

    private static IEnumerable<AgentEvent> ToolUse(ClaudeToolUseBlock toolUse, ClaudeCodeMedia? media)
    {
        var name = toolUse.Name ?? "unknown";
        var hasInput = toolUse.Input.ValueKind != JsonValueKind.Undefined;
        media?.RememberToolUse(toolUse.Id, name, toolUse.Input);
        yield return new AgentEvent(
            AgentEventKind.ToolUse,
            ToolName: name,
            ToolUseId: toolUse.Id,
            ToolInput: hasInput ? toolUse.Input.GetRawText() : null);

        if (hasInput && EditedFilePath(name, toolUse.Input) is { Length: > 0 } filePath)
        {
            yield return new AgentEvent(
                AgentEventKind.FileChange,
                ToolName: name,
                ToolUseId: toolUse.Id,
                FilePath: filePath,
                MediaCaptures: media?.Written(filePath));
        }
    }

    public const string SyntheticModel = "<synthetic>";

    public static AgentUsage? Usage(ClaudeApiMessage? message, DateTimeOffset? occurredAt)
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
            CacheWriteLongTokens: usage.CacheCreation?.OneHourInputTokens ?? 0,
            ContextTokens: ContextTokens(usage),
            ContextWindow: null,
            MessageId: message.Id,
            OccurredAt: occurredAt);
    }

    public static long ContextTokens(ClaudeUsage usage) =>
        (usage.InputTokens ?? 0) + (usage.CacheReadInputTokens ?? 0) + (usage.CacheCreationInputTokens ?? 0);

    private static string? EditedFilePath(string toolName, JsonElement input)
    {
        if (toolName is not ("Edit" or "MultiEdit" or "Write" or "NotebookEdit")
            || JsonLine.TryRead(input, ClaudeCodeJsonContext.Default.ClaudeFileToolInput) is not { } fileInput)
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

        StringBuilder text = new();
        foreach (var partText in parts.Select(part => part.Text).OfType<string>())
        {
            if (text.Length > 0)
            {
                text.Append('\n');
            }

            text.Append(partText);
        }

        return text.ToString();
    }
}
