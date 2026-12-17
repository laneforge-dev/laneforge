using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Laneforge.Agents.Codex.Parsing;
using Laneforge.Agents.Codex.Protocol.Rollout;
using Laneforge.Agents.Common.Json;
using Laneforge.Agents.Common.Media;

namespace Laneforge.Agents.Codex.Observed;

internal static partial class CodexRolloutTools
{
    private const string CommandTool = "commandExecution";
    private const string FileChangeTool = "fileChange";
    private const int MaxPendingWritten = 64;

    private static readonly string[] FailurePrefixes =
    [
        "execution error",
        "exec command rejected",
        "aborted by user",
        "apply_patch verification failed",
        "patch rejected"
    ];

    public static void FunctionCall(RolloutFunctionCall call, List<AgentEvent> events)
    {
        if (call.CallId is not { Length: > 0 } id || call.Name is not { Length: > 0 } name)
        {
            return;
        }

        if (name is "shell" or "shell_command" or "exec_command")
        {
            events.Add(CodexToolEvents.Started(id, CommandTool, CommandInput(call.Arguments), null));
            return;
        }

        var toolName = call.Namespace is { Length: > 0 } ns ? $"{ns}.{name}" : name;
        events.Add(CodexToolEvents.Started(id, toolName, call.Arguments, null));
    }

    public static void CustomToolCall(RolloutCustomToolCall call, List<AgentEvent> events)
    {
        if (call.CallId is not { Length: > 0 } id || call.Name is not { Length: > 0 } name)
        {
            return;
        }

        var key = name switch
        {
            "apply_patch" => "patch",
            "exec" => "code",
            _ => "input"
        };
        var input = ToolDataJson.Write(new CodexKeyValue(key, call.Input ?? string.Empty), static (writer, pair) =>
        {
            writer.WriteStartObject();
            writer.WriteString(pair.Key, pair.Value);
            writer.WriteEndObject();
        });
        events.Add(CodexToolEvents.Started(id, name, input, null));
    }

    public static void Output(RolloutToolCallOutput output, CodexObservedState state, List<AgentEvent> events)
    {
        if (output.CallId is not { Length: > 0 } id)
        {
            return;
        }

        var raw = OutputText(output.Output) ?? string.Empty;
        var match = CommandOutput().Match(raw);
        int? exitCode = match.Groups["exit"].Success && int.TryParse(match.Groups["exit"].ValueSpan, CultureInfo.InvariantCulture, out var code) ? code : null;
        long? durationMs = match.Groups["wall"].Success && double.TryParse(match.Groups["wall"].ValueSpan, CultureInfo.InvariantCulture, out var seconds)
            ? (long)Math.Round(seconds * 1000)
            : null;
        var text = match.Success ? raw[match.Length..] : raw;
        var isError = exitCode is not (null or 0) || StartsWithFailure(text);
        IReadOnlyList<AgentMediaCapture> media = output.Output.ValueKind == JsonValueKind.Array ? ToolContentImages.From(output.Output) : [];
        if (state.PendingWritten.Remove(id, out var written) && !isError)
        {
            written.AddRange(media);
            media = written;
        }

        events.Add(new ToolFinished(id, text, isError, CodexToolData.CommandResult(exitCode, durationMs, default), media));
    }

    public static void ImageGeneration(RolloutImageGenerationCall generation, AgentMediaScanner media, List<AgentEvent> events)
    {
        var status = CodexImageGeneration.Status(generation.Status);
        events.Add(CodexImageGeneration.ToolUse(generation.Id, status, generation.RevisedPrompt, default));
        events.Add(CodexImageGeneration.ToolResult(generation.Id, status, generation.RevisedPrompt, default, null, generation.Result, media));
    }

    public static void PatchApplyEnd(RolloutPatchApplyEnd patch, CodexObservedState state, List<AgentEvent> events)
    {
        if (patch.CallId is not { Length: > 0 } id || patch.Changes.ValueKind != JsonValueKind.Object)
        {
            return;
        }

        var paths = new List<CodexPatchPath>();
        foreach (var change in patch.Changes.EnumerateObject())
        {
            paths.Add(new CodexPatchPath(change.Name, JsonElementReader.String(change.Value, "type") ?? "update", JsonElementReader.String(change.Value, "move_path")));
        }

        var input = ToolDataJson.Write(patch.Changes, static (writer, changes) =>
        {
            writer.WriteStartArray();
            foreach (var change in changes.EnumerateObject())
            {
                var value = change.Value;
                writer.WriteStartObject();
                writer.WriteString("path"u8, change.Name);
                writer.WriteStartObject("kind"u8);
                writer.WriteString("type"u8, JsonElementReader.String(value, "type") ?? "update");
                if (JsonElementReader.String(value, "move_path") is { } movePath)
                {
                    writer.WriteString("move_path"u8, movePath);
                }

                writer.WriteEndObject();
                writer.WriteString("diff"u8, JsonElementReader.String(value, "unified_diff") ?? JsonElementReader.String(value, "content") ?? string.Empty);
                writer.WriteEndObject();
            }

            writer.WriteEndArray();
        });
        events.Add(CodexToolEvents.Started(id, FileChangeTool, input, paths.Count > 0 ? paths[0].Path : null));
        var failed = patch.Success == false;
        List<AgentMediaCapture>? written = null;
        foreach (var path in paths)
        {
            events.Add(new FileChanged(path.Path, id));
            if (!failed)
            {
                foreach (var capture in CodexToolData.Written(state.Media, path.Type, path.Path, path.MovePath))
                {
                    (written ??= []).Add(capture);
                }
            }
        }

        var isExec = id.StartsWith("exec-", StringComparison.Ordinal);
        if (failed && isExec)
        {
            events.Add(new ToolFinished(id, patch.Stderr is { Length: > 0 } stderr ? stderr : patch.Status, true, null, []));
        }
        else if (written is not null)
        {
            if (isExec)
            {
                events.Add(new ToolFinished(id, null, false, null, written));
            }
            else if (state.PendingWritten.Count < MaxPendingWritten)
            {
                state.PendingWritten[id] = written;
            }
        }
    }

    public static void WebSearchEnd(RolloutWebSearchEnd search, List<AgentEvent> events)
    {
        if (search.CallId is not { Length: > 0 } id)
        {
            return;
        }

        events.Add(CodexToolEvents.Started(id, "webSearch", CodexToolData.WebSearchInput(search.Query, search.Action), null));
        if (search.Results.ValueKind == JsonValueKind.Array && search.Results.GetArrayLength() > 0)
        {
            events.Add(new ToolFinished(id, search.Results.GetRawText(), false, null, []));
        }
    }

    public static void McpToolCallEnd(RolloutMcpToolCallEnd call, List<AgentEvent> events)
    {
        if (call.CallId is not { Length: > 0 } id || call.Invocation is not { Tool: { Length: > 0 } tool } invocation)
        {
            return;
        }

        events.Add(CodexToolEvents.Started(
            id,
            CodexToolData.McpName(invocation.Server, tool),
            invocation.Arguments.ValueKind == JsonValueKind.Undefined ? null : invocation.Arguments.GetRawText(),
            null));
        var result = McpResult(call.Result);
        long? durationMs = call.Duration is { } duration ? ((duration.Secs ?? 0) * 1000) + ((duration.Nanos ?? 0) / 1_000_000) : null;
        events.Add(new ToolFinished(id, result.Text, result.IsError, CodexToolData.DurationResult(durationMs), result.IsError ? [] : McpMedia(invocation, call.Result)));
    }

    private static IReadOnlyList<AgentMediaCapture> McpMedia(RolloutMcpInvocation invocation, JsonElement result)
    {
        if (SharedMediaResults.IsShareFileTool(invocation.Server, invocation.Tool))
        {
            return SharedMediaResults.Capture(result, SharedMediaResults.PathArgument(invocation.Arguments)) is { } shared ? [shared] : [];
        }

        return ToolContentImages.From(result);
    }

    private static CodexMcpResult McpResult(JsonElement result)
    {
        if (result.ValueKind != JsonValueKind.Object)
        {
            return new CodexMcpResult(CodexToolData.RawText(result), false);
        }

        if (result.TryGetProperty("Err"u8, out var error))
        {
            return new CodexMcpResult(CodexToolData.RawText(error), true);
        }

        if (result.TryGetProperty("Ok"u8, out var ok))
        {
            var isError = ok.ValueKind == JsonValueKind.Object && ok.TryGetProperty("isError"u8, out var flag) && flag.ValueKind == JsonValueKind.True;
            return new CodexMcpResult(CodexToolData.RawText(ok), isError);
        }

        return new CodexMcpResult(result.GetRawText(), false);
    }

    private static bool StartsWithFailure(string text)
    {
        foreach (var prefix in FailurePrefixes)
        {
            if (text.StartsWith(prefix, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    private static string CommandInput(string? arguments)
    {
        try
        {
            using var document = JsonDocument.Parse(arguments ?? "{}");
            var root = document.RootElement;
            var command = string.Empty;
            string? workdir = null;
            if (root.ValueKind == JsonValueKind.Object)
            {
                var value = root.TryGetProperty("command"u8, out var named) ? named : root.TryGetProperty("cmd"u8, out var cmd) ? cmd : default;
                command = CommandText(value);
                workdir = JsonElementReader.String(root, "workdir");
            }

            return WriteCommand(command, workdir);
        }
        catch (JsonException)
        {
            return WriteCommand(arguments ?? string.Empty, null);
        }
    }

    private static string WriteCommand(string command, string? workdir) =>
        ToolDataJson.Write(new CodexKeyValue(command, workdir ?? string.Empty), static (writer, pair) =>
        {
            writer.WriteStartObject();
            writer.WriteString("command"u8, pair.Key);
            if (pair.Value.Length > 0)
            {
                writer.WriteString("cwd"u8, pair.Value);
            }

            writer.WriteEndObject();
        });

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

        var parts = new List<string>();
        foreach (var part in command.EnumerateArray())
        {
            if (part.ValueKind == JsonValueKind.String)
            {
                parts.Add(part.GetString() ?? string.Empty);
            }
        }

        return parts.Count >= 3 && parts[1] is "-lc" or "-c" or "-Command"
            ? string.Join(" ", parts.GetRange(2, parts.Count - 2))
            : string.Join(' ', parts);
    }

    private static string? OutputText(JsonElement output)
    {
        if (output.ValueKind != JsonValueKind.Array)
        {
            return CodexToolData.RawText(output);
        }

        var text = new StringBuilder();
        foreach (var part in output.EnumerateArray())
        {
            if (JsonElementReader.String(part, "text") is { } partText)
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

    [GeneratedRegex(@"\A(?:Exit code: (?<exit>-?\d+)\r?\n)?Wall time:? (?<wall>[\d.]+) s(?:econds)?\r?\n(?:Output:\r?\n)?")]
    private static partial Regex CommandOutput();
}
