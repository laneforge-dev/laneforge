using System.Text.Json;
using System.Text.Json.Nodes;
using Laneforge.Core.Agents.Json;
using Laneforge.Core.Agents.Media;
using Laneforge.Core.Media.Models;

namespace Laneforge.Core.Agents.Codex;

internal static class CodexToolData
{
    public static string McpName(string? server, string tool) =>
        server is { Length: > 0 } ? $"mcp__{server}__{tool}" : tool;

    public static string? CommandResult(int? exitCode, long? durationMs, JsonElement commandActions = default)
    {
        JsonObject data = [];
        if (exitCode is { } code)
        {
            data["exitCode"] = code;
        }

        if (durationMs is { } duration)
        {
            data["durationMs"] = duration;
        }

        if (commandActions.ValueKind == JsonValueKind.Array && commandActions.GetArrayLength() > 0)
        {
            data["commandActions"] = JsonNode.Parse(commandActions.GetRawText());
        }

        return data.Count > 0 ? ToolDataJson.Write(data) : null;
    }

    public static string? DurationResult(long? durationMs) => CommandResult(null, durationMs);

    public static string PathInput(string? path)
    {
        JsonObject input = [];
        input["path"] = path;
        return ToolDataJson.Write(input);
    }

    public static IReadOnlyList<MediaCapture>? Written(AgentMediaScanner? media, string? changeType, string path, string? movePath) =>
        media is not null && changeType is not "delete" && media.Written(movePath is { Length: > 0 } ? movePath : path) is { } capture
            ? [capture]
            : null;

    public static string WebSearchInput(string? query, JsonElement action)
    {
        JsonObject input = [];
        if (query is not null)
        {
            input["query"] = query;
        }

        if (action.ValueKind == JsonValueKind.Object)
        {
            input["action"] = JsonNode.Parse(action.GetRawText());
        }

        return ToolDataJson.Write(input);
    }

    public static string? RawText(JsonElement value) =>
        value.ValueKind switch
        {
            JsonValueKind.Undefined or JsonValueKind.Null => null,
            JsonValueKind.String => value.GetString(),
            _ => value.GetRawText()
        };
}
