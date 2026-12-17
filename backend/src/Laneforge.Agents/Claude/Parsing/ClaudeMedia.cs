using System.Text.Json;
using Laneforge.Agents.Claude.Protocol.Content;
using Laneforge.Agents.Common.Json;
using Laneforge.Agents.Common.Media;

namespace Laneforge.Agents.Claude.Parsing;

internal sealed class ClaudeMedia
{
    private const int MaxTrackedToolUses = 512;
    private readonly Dictionary<string, ClaudeToolUseTrace> _toolUses = new(StringComparer.Ordinal);

    public ClaudeMedia(string? workingDirectory, AgentMediaScanner? scanner = null)
    {
        Scanner = scanner ?? new AgentMediaScanner();
        Scanner.Cwd = workingDirectory;
    }

    public AgentMediaScanner Scanner { get; }

    public IReadOnlyList<AgentMediaCapture> Mentioned(string? text) => Scanner.Mentioned(text);

    public void RememberToolUse(string? id, string name, string? filePath, JsonElement input)
    {
        if (id is not { Length: > 0 })
        {
            return;
        }

        if (_toolUses.Count >= MaxTrackedToolUses)
        {
            _toolUses.Clear();
        }

        var path = SharedMediaResults.IsQualifiedShareFileTool(name) ? SharedMediaResults.PathArgument(input) : filePath;
        _toolUses[id] = new ClaudeToolUseTrace(name, path);
    }

    public IReadOnlyList<AgentMediaCapture> ToolResult(ClaudeToolResultBlock result, JsonElement toolUseResult, bool hasSidecar)
    {
        ClaudeToolUseTrace? trace = null;
        if (result.ToolUseId is { Length: > 0 } id && _toolUses.Remove(id, out var known))
        {
            trace = known;
        }

        if (trace is not null && SharedMediaResults.IsQualifiedShareFileTool(trace.Name))
        {
            if (result.IsError == true)
            {
                return [];
            }

            var shared = (hasSidecar ? SharedMediaResults.Capture(toolUseResult, trace.FilePath) : null)
                         ?? SharedMediaResults.Capture(PartsText(result.Content), trace.FilePath);
            return shared is null ? [] : [shared];
        }

        if (trace is not null && result.IsError != true && ClaudeToolCategories.IsFileWrite(trace.Name))
        {
            return Scanner.Written(trace.FilePath) is { } written ? [written] : [];
        }

        var nameHint = trace?.FilePath;
        List<AgentMediaCapture>? captures = null;
        if (result.Content?.Parts is { } parts)
        {
            foreach (var part in parts)
            {
                if (part is { Type: "image", Source: { Type: "base64" or null } source }
                    && InlineMediaImages.FromBase64(source.Data, source.MediaType, nameHint, (captures?.Count ?? 0) + 1) is { } capture)
                {
                    (captures ??= []).Add(capture);
                }
            }
        }

        if (captures is null && hasSidecar && SidecarImage(toolUseResult, nameHint) is { } sidecar)
        {
            return [sidecar];
        }

        return captures ?? (IReadOnlyList<AgentMediaCapture>)[];
    }

    private static AgentMediaCapture? SidecarImage(JsonElement toolUseResult, string? nameHint)
    {
        if (JsonElementReader.String(toolUseResult, "type") != "image"
            || !toolUseResult.TryGetProperty("file", out var file)
            || file.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        return InlineMediaImages.FromBase64(JsonElementReader.String(file, "base64"), JsonElementReader.String(file, "type"), nameHint, 1);
    }

    private static string? PartsText(ClaudeToolResultContent? content)
    {
        if (content?.Parts is not { } parts)
        {
            return content?.Text;
        }

        foreach (var part in parts)
        {
            if (part.Text is { } text && text.AsSpan().TrimStart().StartsWith('{'))
            {
                return text;
            }
        }

        return null;
    }
}
