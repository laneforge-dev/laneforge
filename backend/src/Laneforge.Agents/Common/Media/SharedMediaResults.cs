using System.Text.Json;

namespace Laneforge.Agents.Common.Media;

internal static class SharedMediaResults
{
    public const string ToolName = "share_file";
    private const string OwnTool = "mcp__laneforge__" + ToolName;
    private const string OwnPluginTool = "mcp__plugin_laneforge_laneforge__" + ToolName;
    private const string ServerMarker = "laneforge";
    private static readonly string[] NestedNames = ["structuredContent", "Ok", "result", "content"];

    public static bool IsShareFileTool(string? server, string? tool) =>
        tool == ToolName && server is { Length: > 0 } && server.Contains(ServerMarker, StringComparison.OrdinalIgnoreCase);

    public static bool IsQualifiedShareFileTool(string? qualifiedName) =>
        qualifiedName is { Length: > 0 }
        && qualifiedName.StartsWith("mcp__", StringComparison.Ordinal)
        && qualifiedName.EndsWith("__" + ToolName, StringComparison.Ordinal)
        && qualifiedName.Contains(ServerMarker, StringComparison.OrdinalIgnoreCase);

    public static bool IsOwnShareFileTool(string? qualifiedName) => qualifiedName is OwnTool or OwnPluginTool;

    public static AgentMediaCapture? Capture(JsonElement result, string? sharedPath) =>
        MediaId(result) is null ? null : Sent(sharedPath);

    public static AgentMediaCapture? Capture(string? resultText, string? sharedPath)
    {
        if (resultText is not { Length: > 0 })
        {
            return null;
        }

        try
        {
            using var document = JsonDocument.Parse(resultText);
            return Capture(document.RootElement, sharedPath);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    public static string? PathArgument(JsonElement arguments)
    {
        if (arguments.ValueKind == JsonValueKind.String && arguments.GetString() is { Length: > 0 } text)
        {
            try
            {
                using var document = JsonDocument.Parse(text);
                return PathArgument(document.RootElement);
            }
            catch (JsonException)
            {
                return null;
            }
        }

        return arguments.ValueKind == JsonValueKind.Object
               && arguments.TryGetProperty("path", out var path)
               && path.ValueKind == JsonValueKind.String
            ? path.GetString()
            : null;
    }

    private static AgentMediaCapture Sent(string? sharedPath)
    {
        var name = sharedPath is { Length: > 0 } && Path.GetFileName(sharedPath) is { Length: > 0 } fileName ? fileName : string.Empty;
        return MediaCaptures.File(
            sharedPath is { Length: > 0 } ? MediaFileTypes.KindOf(sharedPath) : AgentMediaKind.File,
            AgentMediaSources.Sent,
            name,
            sharedPath is { Length: > 0 } ? MediaFileTypes.ImageTypeOf(sharedPath) : null,
            sharedPath);
    }

    private static Guid? MediaId(JsonElement element)
    {
        switch (element.ValueKind)
        {
            case JsonValueKind.Object:
                if (element.TryGetProperty("mediaId", out var id) && id.ValueKind == JsonValueKind.String && Guid.TryParse(id.GetString(), out var mediaId))
                {
                    return mediaId;
                }

                foreach (var name in NestedNames)
                {
                    if (element.TryGetProperty(name, out var nested) && MediaId(nested) is { } nestedId)
                    {
                        return nestedId;
                    }
                }

                return element.TryGetProperty("text", out var text) && text.ValueKind == JsonValueKind.String
                    ? MediaIdFromText(text.GetString())
                    : null;
            case JsonValueKind.Array:
                foreach (var item in element.EnumerateArray())
                {
                    if (MediaId(item) is { } itemId)
                    {
                        return itemId;
                    }
                }

                return null;
            case JsonValueKind.String:
                return MediaIdFromText(element.GetString());
            default:
                return null;
        }
    }

    private static Guid? MediaIdFromText(string? text)
    {
        if (text is not { Length: > 0 } || text.TrimStart() is not ['{', ..])
        {
            return null;
        }

        try
        {
            using var document = JsonDocument.Parse(text);
            return document.RootElement.ValueKind == JsonValueKind.Object ? MediaId(document.RootElement) : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
