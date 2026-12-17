using System.Text.Json;
using Laneforge.Agents.Common.Json;
using Laneforge.Agents.Common.Media;

namespace Laneforge.Agents.Codex.Parsing;

internal static class CodexImageGeneration
{
    public const string ToolName = "imageGeneration";
    public const string InProgress = "inProgress";
    public const string Completed = "completed";
    public const string Failed = "failed";

    public static string Status(string? status) => status switch
    {
        "completed" => Completed,
        "failed" or "incomplete" or "cancelled" or "canceled" => Failed,
        _ => InProgress
    };

    public static ToolStarted ToolUse(string? id, string status, string? revisedPrompt, JsonElement failure) =>
        new(new AgentToolCall(id ?? string.Empty, ToolName, AgentToolCategory.Other, Data(status, revisedPrompt, failure), null));

    public static ToolFinished ToolResult(string? id, string status, string? revisedPrompt, JsonElement failure, string? savedPath, string? base64Result, AgentMediaScanner media)
    {
        IReadOnlyList<AgentMediaCapture> captures = [];
        if (status == Completed)
        {
            var capture = media.ImageFile(savedPath, AgentMediaSources.Generated, revisedPrompt) ?? Inline(base64Result, id, revisedPrompt);
            captures = capture is null ? [] : [capture];
        }

        return new ToolFinished(id ?? string.Empty, revisedPrompt, status == Failed, Data(status, revisedPrompt, failure), captures);
    }

    public static string Data(string status, string? revisedPrompt, JsonElement failure) =>
        ToolDataJson.Write(new CodexImageGenerationData(status, revisedPrompt, failure), static (writer, data) =>
        {
            writer.WriteStartObject();
            writer.WriteString("status"u8, data.Status);
            writer.WriteString("revisedPrompt"u8, data.RevisedPrompt);
            writer.WritePropertyName("failure"u8);
            if (data.Failure.ValueKind == JsonValueKind.Object)
            {
                writer.WriteStartObject();
                writer.WriteString("type"u8, data.Failure.TryGetProperty("type"u8, out var type) && type.ValueKind == JsonValueKind.String ? type.GetString() : "unknown");
                writer.WritePropertyName("resetsAt"u8);
                if (data.Failure.TryGetProperty("resetsAt"u8, out var resetsAt) && resetsAt.ValueKind == JsonValueKind.Number && resetsAt.TryGetInt64(out var seconds))
                {
                    writer.WriteNumberValue(seconds);
                }
                else
                {
                    writer.WriteNullValue();
                }

                writer.WriteEndObject();
            }
            else
            {
                writer.WriteNullValue();
            }

            writer.WriteEndObject();
        });

    private static AgentMediaCapture? Inline(string? base64Result, string? id, string? revisedPrompt) =>
        InlineMediaImages.FromBase64(base64Result, null, id is { Length: > 0 } ? $"{id}.png" : null, 1, AgentMediaSources.Generated) is { } capture
            ? capture with { Caption = revisedPrompt }
            : null;
}
