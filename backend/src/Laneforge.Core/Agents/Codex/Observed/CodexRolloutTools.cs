using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Laneforge.Core.Agents.Codex;
using Laneforge.Core.Agents.Codex.Protocol.Rollout;
using Laneforge.Core.Agents.Json;
using Laneforge.Core.Agents.Media;
using Laneforge.Core.Media.Models;

namespace Laneforge.Core.Agents.Observed;

internal static partial class CodexRolloutTools
{
    private const string CommandTool = "commandExecution";
    private const string FileChangeTool = "fileChange";

    private static readonly HashSet<string> CommandFunctions = new(StringComparer.Ordinal) { "shell", "shell_command", "exec_command" };

    private static readonly string[] FailurePrefixes =
    [
        "execution error",
        "exec command rejected",
        "aborted by user",
        "apply_patch verification failed",
        "patch rejected"
    ];

    public static IEnumerable<AgentEvent> FunctionCall(RolloutFunctionCall call)
    {
        if (call.CallId is not { Length: > 0 } id || call.Name is not { Length: > 0 } name)
        {
            return [];
        }

        if (CommandFunctions.Contains(name))
        {
            return [new AgentEvent(AgentEventKind.ToolUse, ToolName: CommandTool, ToolUseId: id, ToolInput: CommandInput(call.Arguments))];
        }

        var toolName = call.Namespace is { Length: > 0 } ns ? $"{ns}.{name}" : name;
        return [new AgentEvent(AgentEventKind.ToolUse, ToolName: toolName, ToolUseId: id, ToolInput: call.Arguments)];
    }

    public static IEnumerable<AgentEvent> CustomToolCall(RolloutCustomToolCall call)
    {
        if (call.CallId is not { Length: > 0 } id || call.Name is not { Length: > 0 } name)
        {
            return [];
        }

        var key = name switch
        {
            "apply_patch" => "patch",
            "exec" => "code",
            _ => "input"
        };
        JsonObject input = [];
        input[key] = call.Input ?? string.Empty;
        return [new AgentEvent(AgentEventKind.ToolUse, ToolName: name, ToolUseId: id, ToolInput: ToolDataJson.Write(input))];
    }

    public static IEnumerable<AgentEvent> Output(RolloutToolCallOutput output)
    {
        if (output.CallId is not { Length: > 0 } id)
        {
            return [];
        }

        var raw = OutputText(output.Output) ?? string.Empty;
        var match = CommandOutput().Match(raw);
        int? exitCode = match.Groups["exit"].Success && int.TryParse(match.Groups["exit"].ValueSpan, out var code) ? code : null;
        long? durationMs = match.Groups["wall"].Success && double.TryParse(match.Groups["wall"].ValueSpan, System.Globalization.CultureInfo.InvariantCulture, out var seconds)
            ? (long)Math.Round(seconds * 1000)
            : null;
        var text = match.Success ? raw[match.Length..] : raw;
        var isError = exitCode is not (null or 0) || FailurePrefixes.Any(prefix => text.StartsWith(prefix, StringComparison.Ordinal));

        return
        [
            new AgentEvent(
                AgentEventKind.ToolResult,
                Text: text,
                ToolUseId: id,
                IsError: isError,
                ToolResultData: CodexToolData.CommandResult(exitCode, durationMs),
                MediaCaptures: output.Output.ValueKind == JsonValueKind.Array ? ToolContentImages.From(output.Output) : null)
        ];
    }

    public static IEnumerable<AgentEvent> ImageGeneration(RolloutImageGenerationCall generation)
    {
        var status = CodexImageGeneration.Status(generation.Status);
        return
        [
            CodexImageGeneration.ToolUse(generation.Id, status, generation.RevisedPrompt),
            CodexImageGeneration.ToolResult(generation.Id, status, generation.RevisedPrompt, default, null, generation.Result, null)
        ];
    }

    public static IEnumerable<AgentEvent> PatchApplyEnd(RolloutPatchApplyEnd patch, AgentMediaScanner? media = null)
    {
        if (patch.CallId is not { Length: > 0 } id || patch.Changes.ValueKind != JsonValueKind.Object)
        {
            yield break;
        }

        JsonArray changes = [];
        List<(string Path, IReadOnlyList<MediaCapture>? Written)> paths = [];
        foreach (var change in patch.Changes.EnumerateObject())
        {
            var value = change.Value;
            JsonObject kind = [];
            var type = StringProperty(value, "type") ?? "update";
            kind["type"] = type;
            var movePath = StringProperty(value, "move_path");
            if (movePath is not null)
            {
                kind["move_path"] = movePath;
            }

            JsonObject entry = [];
            entry["path"] = change.Name;
            entry["kind"] = kind;
            entry["diff"] = StringProperty(value, "unified_diff") ?? StringProperty(value, "content") ?? string.Empty;
            changes.Add((JsonNode)entry);
            paths.Add((change.Name, patch.Success == false ? null : CodexToolData.Written(media, type, change.Name, movePath)));
        }

        yield return new AgentEvent(AgentEventKind.ToolUse, ToolName: FileChangeTool, ToolUseId: id, ToolInput: ToolDataJson.Write(changes));
        foreach (var (path, written) in paths)
        {
            yield return new AgentEvent(AgentEventKind.FileChange, ToolName: FileChangeTool, ToolUseId: id, FilePath: path, MediaCaptures: written);
        }

        if (patch.Success == false && id.StartsWith("exec-", StringComparison.Ordinal))
        {
            yield return new AgentEvent(AgentEventKind.ToolResult, Text: patch.Stderr is { Length: > 0 } stderr ? stderr : patch.Status, ToolUseId: id, IsError: true);
        }
    }

    public static IEnumerable<AgentEvent> WebSearchEnd(RolloutWebSearchEnd search)
    {
        if (search.CallId is not { Length: > 0 } id)
        {
            yield break;
        }

        yield return new AgentEvent(
            AgentEventKind.ToolUse,
            ToolName: "webSearch",
            ToolUseId: id,
            ToolInput: CodexToolData.WebSearchInput(search.Query, search.Action),
            Text: search.Query);

        if (search.Results.ValueKind == JsonValueKind.Array && search.Results.GetArrayLength() > 0)
        {
            yield return new AgentEvent(AgentEventKind.ToolResult, Text: search.Results.GetRawText(), ToolUseId: id);
        }
    }

    public static IEnumerable<AgentEvent> McpToolCallEnd(RolloutMcpToolCallEnd call)
    {
        if (call.CallId is not { Length: > 0 } id || call.Invocation is not { Tool: { Length: > 0 } tool } invocation)
        {
            yield break;
        }

        yield return new AgentEvent(
            AgentEventKind.ToolUse,
            ToolName: CodexToolData.McpName(invocation.Server, tool),
            ToolUseId: id,
            ToolInput: invocation.Arguments.ValueKind == JsonValueKind.Undefined ? null : invocation.Arguments.GetRawText());

        var (text, isError) = McpResult(call.Result);
        long? durationMs = call.Duration is { } duration ? ((duration.Secs ?? 0) * 1000) + ((duration.Nanos ?? 0) / 1_000_000) : null;
        yield return new AgentEvent(
            AgentEventKind.ToolResult,
            Text: text,
            ToolUseId: id,
            IsError: isError,
            ToolResultData: CodexToolData.DurationResult(durationMs),
            MediaCaptures: isError ? null : McpMedia(invocation, call.Result));
    }

    private static IReadOnlyList<MediaCapture>? McpMedia(RolloutMcpInvocation invocation, JsonElement result)
    {
        if (SharedMediaResults.IsCodexShareFile(invocation.Server, invocation.Tool))
        {
            return SharedMediaResults.Capture(result, SharedMediaResults.PathArgument(invocation.Arguments)) is { } shared ? [shared] : null;
        }

        return ToolContentImages.From(result);
    }

    private static (string? Text, bool IsError) McpResult(JsonElement result)
    {
        if (result.ValueKind != JsonValueKind.Object)
        {
            return (CodexToolData.RawText(result), false);
        }

        if (result.TryGetProperty("Err", out var error))
        {
            return (CodexToolData.RawText(error), true);
        }

        if (result.TryGetProperty("Ok", out var ok))
        {
            var isError = ok.ValueKind == JsonValueKind.Object
                          && ok.TryGetProperty("isError", out var flag)
                          && flag.ValueKind == JsonValueKind.True;
            return (CodexToolData.RawText(ok), isError);
        }

        return (result.GetRawText(), false);
    }

    private static string CommandInput(string? arguments)
    {
        JsonObject input = [];
        try
        {
            using var document = JsonDocument.Parse(arguments ?? "{}");
            var root = document.RootElement;
            if (root.ValueKind == JsonValueKind.Object)
            {
                var command = root.TryGetProperty("command", out var value) ? value : root.TryGetProperty("cmd", out var cmd) ? cmd : default;
                input["command"] = CommandText(command);
                if (StringProperty(root, "workdir") is { } workdir)
                {
                    input["cwd"] = workdir;
                }
            }
        }
        catch (JsonException)
        {
            input["command"] = arguments ?? string.Empty;
        }

        return ToolDataJson.Write(input);
    }

    private static string CommandText(JsonElement command)
    {
        if (command.ValueKind == JsonValueKind.String)
        {
            return command.GetString() ?? string.Empty;
        }

        if (command.ValueKind != JsonValueKind.Array)
        {
            return string.Empty;
        }

        var parts = command.EnumerateArray()
            .Where(part => part.ValueKind == JsonValueKind.String)
            .Select(part => part.GetString() ?? string.Empty)
            .ToList();
        return parts.Count >= 3 && parts[1] is "-lc" or "-c" or "-Command"
            ? string.Join(' ', parts.Skip(2))
            : string.Join(' ', parts);
    }

    private static string? OutputText(JsonElement output)
    {
        if (output.ValueKind != JsonValueKind.Array)
        {
            return CodexToolData.RawText(output);
        }

        StringBuilder text = new();
        foreach (var part in output.EnumerateArray())
        {
            if (part.ValueKind == JsonValueKind.Object && StringProperty(part, "text") is { } partText)
            {
                if (text.Length > 0)
                {
                    text.Append('\n');
                }

                text.Append(partText);
            }
        }

        return text.ToString();
    }

    private static string? StringProperty(JsonElement element, string name) =>
        element.ValueKind == JsonValueKind.Object
        && element.TryGetProperty(name, out var value)
        && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;

    [GeneratedRegex(@"\A(?:Exit code: (?<exit>-?\d+)\r?\n)?Wall time:? (?<wall>[\d.]+) s(?:econds)?\r?\n(?:Output:\r?\n)?")]
    private static partial Regex CommandOutput();
}
