using System.Text.Json;
using Laneforge.Core.Agents.ClaudeCode.Protocol.Content;
using Laneforge.Core.Agents.Json;
using Laneforge.Core.Agents.Media;
using Laneforge.Core.Media.Models;

namespace Laneforge.Core.Agents.ClaudeCode;

internal sealed class ClaudeCodeMedia(AgentMediaScanner? scanner = null)
{
    private const int MaxTrackedToolUses = 512;

    private readonly Dictionary<string, ClaudeToolUseTrace> _toolUses = new(StringComparer.Ordinal);

    public AgentMediaScanner Scanner { get; } = scanner ?? new AgentMediaScanner();

    public IReadOnlyList<MediaCapture>? Mentioned(string? text) => Scanner.Mentioned(text);

    public IReadOnlyList<MediaCapture>? Written(string? filePath) => Scanner.Written(filePath) is { } capture ? [capture] : null;

    public void RememberToolUse(string? id, string name, JsonElement input)
    {
        if (id is not { Length: > 0 })
        {
            return;
        }

        if (_toolUses.Count >= MaxTrackedToolUses)
        {
            _toolUses.Clear();
        }

        var path = SharedMediaResults.IsClaudeShareFile(name)
            ? SharedMediaResults.PathArgument(input)
            : JsonLine.TryRead(input, ClaudeCodeJsonContext.Default.ClaudeFileToolInput)?.FilePath;
        _toolUses[id] = new ClaudeToolUseTrace(name, path);
    }

    public IReadOnlyList<MediaCapture>? ToolResult(ClaudeToolResultBlock result, JsonElement toolUseResult, bool hasSidecar)
    {
        ClaudeToolUseTrace? trace = null;
        if (result.ToolUseId is { Length: > 0 } id && _toolUses.Remove(id, out var known))
        {
            trace = known;
        }

        if (trace is not null && SharedMediaResults.IsClaudeShareFile(trace.Name))
        {
            if (result.IsError == true)
            {
                return null;
            }

            var shared = (hasSidecar ? SharedMediaResults.Capture(toolUseResult, trace.FilePath) : null)
                         ?? SharedMediaResults.Capture(PartsText(result.Content), trace.FilePath);
            return shared is null ? null : [shared];
        }

        var nameHint = trace?.FilePath;
        List<MediaCapture> captures = [];
        foreach (var part in result.Content?.Parts ?? [])
        {
            if (part is { Type: "image", Source: { Type: "base64" or null } source }
                && InlineMediaImages.FromBase64(source.Data, source.MediaType, nameHint, captures.Count + 1) is { } capture)
            {
                captures.Add(capture);
            }
        }

        if (captures.Count == 0 && hasSidecar && SidecarImage(toolUseResult, nameHint) is { } sidecar)
        {
            captures.Add(sidecar);
        }

        return captures.Count > 0 ? captures : null;
    }

    private static MediaCapture? SidecarImage(JsonElement toolUseResult, string? nameHint)
    {
        if (toolUseResult.ValueKind != JsonValueKind.Object
            || !toolUseResult.TryGetProperty("type", out var type)
            || type.ValueKind != JsonValueKind.String
            || type.GetString() != "image"
            || !toolUseResult.TryGetProperty("file", out var file)
            || file.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        return InlineMediaImages.FromBase64(Text(file, "base64"), Text(file, "type"), nameHint, 1);
    }

    private static string? PartsText(ClaudeToolResultContent? content) =>
        content?.Parts is { } parts
            ? parts.Select(part => part.Text).OfType<string>().FirstOrDefault(text => text.TrimStart().StartsWith('{'))
            : content?.Text;

    private static string? Text(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;
}
