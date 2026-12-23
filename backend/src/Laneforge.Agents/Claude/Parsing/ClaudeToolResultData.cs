using System.Collections.Frozen;
using System.Text.Json;
using Laneforge.Agents.Common.Json;

namespace Laneforge.Agents.Claude.Parsing;

internal static class ClaudeToolResultData
{
    private const int MaxPatchLines = 2000;

    private static readonly FrozenSet<string> ScalarKeys = new[]
    {
        "type", "filePath", "userModified", "replaceAll", "numLines", "startLine", "totalLines", "numFiles", "mode", "truncated",
        "totalMatches", "durationMs", "durationSeconds", "code", "codeText", "bytes", "url", "interrupted",
        "returnCodeInterpretation", "status", "agentType", "totalDurationMs", "totalToolUseCount"
    }.ToFrozenSet(StringComparer.Ordinal);

    public static string? From(JsonElement toolUseResult)
    {
        if (toolUseResult.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        var hasFile = toolUseResult.TryGetProperty("file", out var file) && file.ValueKind == JsonValueKind.Object && HasScalars(file);
        var hasPatch = toolUseResult.TryGetProperty("structuredPatch", out var patch) && IsSmallPatch(patch);
        if (!HasScalars(toolUseResult) && !hasFile && !hasPatch)
        {
            return null;
        }

        return ToolDataJson.Write(toolUseResult, (writer, source) =>
        {
            writer.WriteStartObject();
            WriteScalars(writer, source);
            if (hasFile)
            {
                writer.WriteStartObject("file"u8);
                WriteScalars(writer, source.GetProperty("file"));
                writer.WriteEndObject();
            }

            if (hasPatch)
            {
                writer.WritePropertyName("structuredPatch"u8);
                source.GetProperty("structuredPatch").WriteTo(writer);
            }

            writer.WriteEndObject();
        });
    }

    private static bool HasScalars(JsonElement source)
    {
        foreach (var property in source.EnumerateObject())
        {
            if (IsScalar(property))
            {
                return true;
            }
        }

        return false;
    }

    private static void WriteScalars(Utf8JsonWriter writer, JsonElement source)
    {
        foreach (var property in source.EnumerateObject())
        {
            if (IsScalar(property))
            {
                property.WriteTo(writer);
            }
        }
    }

    private static bool IsScalar(JsonProperty property) =>
        property.Value.ValueKind is JsonValueKind.String or JsonValueKind.Number or JsonValueKind.True or JsonValueKind.False
        && ScalarKeys.Contains(property.Name);

    private static bool IsSmallPatch(JsonElement patch)
    {
        if (patch.ValueKind != JsonValueKind.Array)
        {
            return false;
        }

        var lines = 0;
        foreach (var hunk in patch.EnumerateArray())
        {
            if (hunk.ValueKind == JsonValueKind.Object && hunk.TryGetProperty("lines", out var hunkLines) && hunkLines.ValueKind == JsonValueKind.Array)
            {
                lines += hunkLines.GetArrayLength();
            }
        }

        return lines <= MaxPatchLines;
    }
}
