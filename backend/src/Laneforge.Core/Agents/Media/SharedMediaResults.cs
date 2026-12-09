using System.Text.Json;
using Laneforge.Core.Media.Models;

namespace Laneforge.Core.Agents.Media;

internal static class SharedMediaResults
{
    private const string ToolName = "share_file";
    private const string ServerMarker = "laneforge";

    public static bool IsClaudeShareFile(string? toolName) =>
        toolName is { Length: > 0 }
        && toolName.StartsWith("mcp__", StringComparison.Ordinal)
        && toolName.EndsWith("__" + ToolName, StringComparison.Ordinal)
        && toolName.Contains(ServerMarker, StringComparison.OrdinalIgnoreCase);

    public static bool IsCodexShareFile(string? server, string? tool) =>
        tool == ToolName && server is { Length: > 0 } && server.Contains(ServerMarker, StringComparison.OrdinalIgnoreCase);

    public static MediaCapture? Capture(JsonElement result, string? sharedPath)
    {
        if (MediaId(result) is not { } mediaId)
        {
            return null;
        }

        var name = sharedPath is { Length: > 0 } && Path.GetFileName(sharedPath) is { Length: > 0 } fileName ? fileName : "shared file";
        return new MediaCapture(
            sharedPath is { Length: > 0 } ? MediaFileTypes.KindOf(sharedPath) : MediaKind.File,
            MediaSources.Sent,
            name,
            sharedPath is { Length: > 0 } ? MediaFileTypes.ImageTypeOf(sharedPath) : null,
            MediaId: mediaId);
    }

    public static MediaCapture? Capture(string? resultText, string? sharedPath)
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

    private static Guid? MediaId(JsonElement element)
    {
        switch (element.ValueKind)
        {
            case JsonValueKind.Object:
                if (element.TryGetProperty("mediaId", out var id) && id.ValueKind == JsonValueKind.String && Guid.TryParse(id.GetString(), out var mediaId))
                {
                    return mediaId;
                }

                foreach (var name in (string[])["structuredContent", "Ok", "result", "content"])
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
