using System.Text.Json;
using Laneforge.Agents.Common.Json;
using Laneforge.Agents.Common.Media;

namespace Laneforge.Agents.Codex.Parsing;

internal static class CodexToolData
{
    public static string McpName(string? server, string tool) =>
        server is { Length: > 0 } ? $"mcp__{server}__{tool}" : tool;

    public static string? CommandResult(int? exitCode, long? durationMs, JsonElement commandActions)
    {
        var hasActions = commandActions.ValueKind == JsonValueKind.Array && commandActions.GetArrayLength() > 0;
        if (exitCode is null && durationMs is null && !hasActions)
        {
            return null;
        }

        return ToolDataJson.Write(new CodexCommandData(exitCode, durationMs, commandActions, hasActions), static (writer, data) =>
        {
            writer.WriteStartObject();
            if (data.ExitCode is { } code)
            {
                writer.WriteNumber("exitCode"u8, code);
            }

            if (data.DurationMs is { } duration)
            {
                writer.WriteNumber("durationMs"u8, duration);
            }

            if (data.HasActions)
            {
                writer.WritePropertyName("commandActions"u8);
                data.Actions.WriteTo(writer);
            }

            writer.WriteEndObject();
        });
    }

    public static string? DurationResult(long? durationMs) => CommandResult(null, durationMs, default);

    public static string PathInput(string? path) => ToolDataJson.Write(path, static (writer, value) =>
    {
        writer.WriteStartObject();
        writer.WriteString("path"u8, value);
        writer.WriteEndObject();
    });

    public static string CommandInput(string command) => ToolDataJson.Write(command, static (writer, value) =>
    {
        writer.WriteStartObject();
        writer.WriteString("command"u8, value);
        writer.WriteEndObject();
    });

    public static string WebSearchInput(string? query, JsonElement action) => ToolDataJson.Write(new CodexWebSearchData(query, action), static (writer, data) =>
    {
        writer.WriteStartObject();
        if (data.Query is not null)
        {
            writer.WriteString("query"u8, data.Query);
        }

        if (data.Action.ValueKind == JsonValueKind.Object)
        {
            writer.WritePropertyName("action"u8);
            data.Action.WriteTo(writer);
        }

        writer.WriteEndObject();
    });

    public static IReadOnlyList<AgentMediaCapture> Written(AgentMediaScanner media, string? changeType, string path, string? movePath) =>
        changeType is not "delete" && media.Written(movePath is { Length: > 0 } ? movePath : path) is { } capture ? [capture] : [];

    public static string? RawText(JsonElement value) => value.ValueKind switch
    {
        JsonValueKind.Undefined or JsonValueKind.Null => null,
        JsonValueKind.String => value.GetString(),
        _ => value.GetRawText()
    };
}
