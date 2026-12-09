using System.Text.Json;
using System.Text.Json.Nodes;
using Laneforge.Core.Agents.Json;
using Laneforge.Core.Agents.Media;
using Laneforge.Core.Media.Models;

namespace Laneforge.Core.Agents.Codex;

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

    public static AgentEvent ToolUse(string? id, string status, string? revisedPrompt, JsonElement failure = default) =>
        new(AgentEventKind.ToolUse, ToolName: ToolName, ToolUseId: id, ToolResultData: Data(status, revisedPrompt, failure));

    public static AgentEvent ToolResult(
        string? id,
        string status,
        string? revisedPrompt,
        JsonElement failure,
        string? savedPath,
        string? base64Result,
        AgentMediaScanner? media)
    {
        IReadOnlyList<MediaCapture>? captures = null;
        if (status == Completed)
        {
            var capture = (media ?? new AgentMediaScanner()).ImageFile(savedPath, MediaSources.Generated, revisedPrompt)
                          ?? Inline(base64Result, id, revisedPrompt);
            captures = capture is null ? null : [capture];
        }

        return new AgentEvent(
            AgentEventKind.ToolResult,
            Text: revisedPrompt,
            ToolUseId: id,
            IsError: status == Failed,
            ToolResultData: Data(status, revisedPrompt, failure),
            MediaCaptures: captures);
    }

    public static string Data(string status, string? revisedPrompt, JsonElement failure)
    {
        JsonObject data = [];
        data["status"] = status;
        data["revisedPrompt"] = revisedPrompt;
        data["failure"] = Failure(failure);
        return ToolDataJson.Write(data);
    }

    private static MediaCapture? Inline(string? base64Result, string? id, string? revisedPrompt) =>
        InlineMediaImages.FromBase64(base64Result, null, id is { Length: > 0 } ? $"{id}.png" : null, 1, MediaSources.Generated) is { } capture
            ? capture with { Caption = revisedPrompt }
            : null;

    private static JsonObject? Failure(JsonElement failure)
    {
        if (failure.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        JsonObject data = [];
        data["type"] = failure.TryGetProperty("type", out var type) && type.ValueKind == JsonValueKind.String ? type.GetString() : "unknown";
        data["resetsAt"] = failure.TryGetProperty("resetsAt", out var resetsAt) && resetsAt.ValueKind == JsonValueKind.Number && resetsAt.TryGetInt64(out var seconds) ? seconds : null;
        return data;
    }
}
