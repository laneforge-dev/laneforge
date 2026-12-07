using System.Text.Json;
using System.Text.Json.Nodes;
using Laneforge.Core.Agents.Json;

namespace Laneforge.Core.Agents.ClaudeCode;

internal static class ClaudeToolResultData
{
    private const int MaxPatchLines = 2000;

    private static readonly HashSet<string> ScalarKeys = new(StringComparer.Ordinal)
    {
        "type",
        "filePath",
        "userModified",
        "replaceAll",
        "numLines",
        "startLine",
        "totalLines",
        "numFiles",
        "mode",
        "truncated",
        "totalMatches",
        "durationMs",
        "durationSeconds",
        "code",
        "codeText",
        "bytes",
        "url",
        "interrupted",
        "returnCodeInterpretation",
        "status",
        "agentType",
        "totalDurationMs",
        "totalToolUseCount"
    };

    public static string? From(JsonElement toolUseResult)
    {
        if (toolUseResult.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        var data = Filter(toolUseResult);
        if (toolUseResult.TryGetProperty("file", out var file) && file.ValueKind == JsonValueKind.Object && Filter(file) is { Count: > 0 } fileData)
        {
            data["file"] = fileData;
        }

        if (toolUseResult.TryGetProperty("structuredPatch", out var patch) && Patch(patch) is { } patchData)
        {
            data["structuredPatch"] = patchData;
        }

        return data.Count > 0 ? ToolDataJson.Write(data) : null;
    }

    private static JsonObject Filter(JsonElement source)
    {
        JsonObject data = [];
        foreach (var property in source.EnumerateObject())
        {
            if (ScalarKeys.Contains(property.Name)
                && property.Value.ValueKind is JsonValueKind.String or JsonValueKind.Number or JsonValueKind.True or JsonValueKind.False)
            {
                data[property.Name] = JsonValue.Create(property.Value);
            }
        }

        return data;
    }

    private static JsonNode? Patch(JsonElement patch)
    {
        if (patch.ValueKind != JsonValueKind.Array)
        {
            return null;
        }

        var lines = 0;
        foreach (var hunk in patch.EnumerateArray())
        {
            if (hunk.ValueKind == JsonValueKind.Object
                && hunk.TryGetProperty("lines", out var hunkLines)
                && hunkLines.ValueKind == JsonValueKind.Array)
            {
                lines += hunkLines.GetArrayLength();
            }
        }

        return lines > MaxPatchLines ? null : JsonNode.Parse(patch.GetRawText());
    }
}
