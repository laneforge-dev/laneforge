using System.Text.Json;

namespace Laneforge.Agents.Common.Media;

internal static class ToolContentImages
{
    private static readonly string[] NestedNames = ["content", "contentItems", "output", "Ok"];

    public static IReadOnlyList<AgentMediaCapture> From(JsonElement content, string? nameHint = null)
    {
        List<AgentMediaCapture> captures = [];
        Collect(content, nameHint, captures, depth: 0);
        return captures.Count > 0 ? captures : [];
    }

    private static void Collect(JsonElement element, string? nameHint, List<AgentMediaCapture> captures, int depth)
    {
        if (depth > 4)
        {
            return;
        }

        switch (element.ValueKind)
        {
            case JsonValueKind.Array:
                foreach (var item in element.EnumerateArray())
                {
                    Collect(item, nameHint, captures, depth + 1);
                }

                break;
            case JsonValueKind.Object:
                if (Image(element, nameHint, captures.Count + 1) is { } capture)
                {
                    captures.Add(capture);
                    break;
                }

                foreach (var name in NestedNames)
                {
                    if (element.TryGetProperty(name, out var nested))
                    {
                        Collect(nested, nameHint, captures, depth + 1);
                    }
                }

                break;
        }
    }

    private static AgentMediaCapture? Image(JsonElement part, string? nameHint, int index) =>
        Text(part, "type") switch
        {
            "image" => InlineMediaImages.FromBase64(Text(part, "data"), Text(part, "mimeType") ?? Text(part, "mime_type"), nameHint, index),
            "input_image" => InlineMediaImages.FromDataUrl(Text(part, "image_url"), nameHint, index),
            "inputImage" => InlineMediaImages.FromDataUrl(Text(part, "imageUrl"), nameHint, index),
            _ => null
        };

    private static string? Text(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;
}
