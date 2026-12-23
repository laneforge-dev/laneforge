using System.Buffers;
using System.Text;
using Laneforge.Agents.Common.Hooks;
using Laneforge.Agents.Models.Hooks;
using Laneforge.App.Abstraction.Live;
using Laneforge.Cli.Commands.Mcp.Tasks;
using Laneforge.Cli.Live;
using Laneforge.Common.Abstraction.Memory;

namespace Laneforge.Cli.Commands.Mcp;

[SingletonService]
internal sealed class McpServer(ILiveApp live, TaskTools tasks, IBufferPool pool)
{
    private const string LatestProtocolVersion = "2025-11-25";
    private const int ParseError = -32700;
    private const int InvalidRequest = -32600;
    private const int MethodNotFound = -32601;
    private const int InvalidParams = -32602;
    private const string UnknownSession = "Laneforge does not know this agent session yet. Try again after the session has shown up in Laneforge.";
    private const string NotRunning = "Laneforge is not running. Start the Laneforge app, then call share_file again.";

    private static readonly string[] ProtocolVersions = [LatestProtocolVersion, "2025-06-18", "2025-03-26", "2024-11-05"];
    private static readonly byte[] NewLine = "\n"u8.ToArray();

    public async Task RunAsync(McpContext context, Stream input, Stream output, CancellationToken cancellationToken)
    {
        using var reader = new StreamReader(input, new UTF8Encoding(false));
        while (await reader.ReadLineAsync(cancellationToken) is { } line)
        {
            if (string.IsNullOrWhiteSpace(line) || await HandleAsync(context, line, cancellationToken) is not { } response)
            {
                continue;
            }

            await output.WriteAsync(response, cancellationToken);
            await output.WriteAsync(NewLine, cancellationToken);
            await output.FlushAsync(cancellationToken);
        }
    }

    public async Task<byte[]?> HandleAsync(McpContext context, string line, CancellationToken cancellationToken)
    {
        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(line);
        }
        catch (JsonException)
        {
            return Error(null, ParseError, "Parse error");
        }

        using (document)
        {
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                return Error(null, InvalidRequest, "Invalid request");
            }

            var id = Property(root, "id");
            var hasId = id is { ValueKind: JsonValueKind.String or JsonValueKind.Number };
            if (Text(root, "method") is not { } method)
            {
                return hasId && Property(root, "result") is null && Property(root, "error") is null
                    ? Error(id, InvalidRequest, "Invalid request")
                    : null;
            }

            if (!hasId)
            {
                return null;
            }

            var parameters = Property(root, "params");
            return method switch
            {
                "initialize" => Result(id, writer => WriteInitialize(writer, context, parameters)),
                "ping" => Result(id, WriteEmpty),
                "tools/list" => Result(id, WriteTools),
                "tools/call" => await CallAsync(id, context, parameters, cancellationToken),
                _ => Error(id, MethodNotFound, $"Method not found: {method}")
            };
        }
    }

    private async Task<byte[]> CallAsync(
        JsonElement? id,
        McpContext context,
        JsonElement? parameters,
        CancellationToken cancellationToken)
    {
        var name = Text(parameters, "name");
        var arguments = Property(parameters, "arguments");
        var meta = Property(parameters, "_meta");
        if (TaskToolDefinitions.Handles(name))
        {
            var caller = new AgentTaskCaller(context.Agent.Value, SessionId(context, meta), context.Cwd);
            var result = await tasks.CallAsync(name!, arguments, caller, cancellationToken);
            return Result(id, writer => WriteTaskResult(writer, result));
        }

        if (name is not ShareFileTool.Name)
        {
            return Error(id, InvalidParams, $"Unknown tool: {name}");
        }

        if (Text(arguments, "path") is not { } path || string.IsNullOrWhiteSpace(path))
        {
            return ToolError(id, "path is required.");
        }

        using var payload = pool.Rent<byte>(512);
        ShareFilePayload.Write(
            payload,
            SessionId(context, meta),
            context.Cwd,
            path,
            Text(arguments, "caption") is { Length: > 0 } caption ? caption : null,
            Text(meta, "claudecode/toolUseId"));
        try
        {
            var reply = await live.HookAsync(context.Agent, AgentHookKind.ShareFile, payload.Written, cancellationToken);
            using var body = reply.Body;
            return body is null ? ToolError(id, UnknownSession) : Result(id, writer => writer.WriteRawValue(body.WrittenSpan));
        }
        catch (LiveHostNotRunningException)
        {
            return ToolError(id, NotRunning);
        }
        catch (CliException exception)
        {
            return ToolError(id, exception.Message);
        }
    }

    private static string? SessionId(McpContext context, JsonElement? meta) =>
        Text(meta, "threadId") ?? Text(Property(meta, "x-codex-turn-metadata"), "thread_id") ?? Text(meta, "sessionId") ?? context.SessionId;

    private static void WriteTaskResult(Utf8JsonWriter writer, TaskToolResult result)
    {
        writer.WriteStartObject();
        writer.WriteStartArray("content");
        writer.WriteStartObject();
        writer.WriteString("type", "text");
        writer.WriteString("text", result.Text);
        writer.WriteEndObject();
        writer.WriteEndArray();
        if (result.Structured is { } structured)
        {
            writer.WritePropertyName("structuredContent");
            writer.WriteRawValue(structured);
        }

        writer.WriteBoolean("isError", result.IsError);
        writer.WriteEndObject();
    }

    private static void WriteInitialize(Utf8JsonWriter writer, McpContext context, JsonElement? parameters)
    {
        var requested = Text(parameters, "protocolVersion");
        writer.WriteStartObject();
        writer.WriteString("protocolVersion", ProtocolVersions.Contains(requested) ? requested : LatestProtocolVersion);
        writer.WriteStartObject("capabilities");
        writer.WriteStartObject("tools");
        writer.WriteBoolean("listChanged", false);
        writer.WriteEndObject();
        writer.WriteEndObject();
        writer.WriteStartObject("serverInfo");
        writer.WriteString("name", "laneforge");
        writer.WriteString("title", "Laneforge");
        writer.WriteString("version", context.Version ?? "0.0.0");
        writer.WriteEndObject();
        writer.WriteString("instructions", ShareFileTool.Instructions + " " + TaskToolNames.Instructions);
        writer.WriteEndObject();
    }

    private static void WriteTools(Utf8JsonWriter writer)
    {
        writer.WriteStartObject();
        writer.WriteStartArray("tools");
        ShareFileTool.WriteDefinition(writer);
        TaskToolDefinitions.Write(writer);
        writer.WriteEndArray();
        writer.WriteEndObject();
    }

    private static void WriteToolError(Utf8JsonWriter writer, string text)
    {
        writer.WriteStartObject();
        writer.WriteStartArray("content");
        writer.WriteStartObject();
        writer.WriteString("type", "text");
        writer.WriteString("text", text);
        writer.WriteEndObject();
        writer.WriteEndArray();
        writer.WriteBoolean("isError", true);
        writer.WriteEndObject();
    }

    private static void WriteEmpty(Utf8JsonWriter writer)
    {
        writer.WriteStartObject();
        writer.WriteEndObject();
    }

    private static byte[] ToolError(JsonElement? id, string message) =>
        Result(id, writer => WriteToolError(writer, message));

    private static byte[] Result(JsonElement? id, Action<Utf8JsonWriter> writeResult) =>
        Envelope(id, writer =>
        {
            writer.WritePropertyName("result");
            writeResult(writer);
        });

    private static byte[] Error(JsonElement? id, int code, string message) =>
        Envelope(id, writer =>
        {
            writer.WriteStartObject("error");
            writer.WriteNumber("code", code);
            writer.WriteString("message", message);
            writer.WriteEndObject();
        });

    private static byte[] Envelope(JsonElement? id, Action<Utf8JsonWriter> writeBody)
    {
        var buffer = new ArrayBufferWriter<byte>();
        using (var writer = new Utf8JsonWriter(buffer))
        {
            writer.WriteStartObject();
            writer.WriteString("jsonrpc", "2.0");
            writer.WritePropertyName("id");
            if (id is { ValueKind: JsonValueKind.String or JsonValueKind.Number } value)
            {
                value.WriteTo(writer);
            }
            else
            {
                writer.WriteNullValue();
            }

            writeBody(writer);
            writer.WriteEndObject();
        }

        return buffer.WrittenSpan.ToArray();
    }

    private static JsonElement? Property(JsonElement? element, string name) =>
        element is { ValueKind: JsonValueKind.Object } value && value.TryGetProperty(name, out var property) ? property : null;

    private static string? Text(JsonElement? element, string name) =>
        Property(element, name) is { ValueKind: JsonValueKind.String } value ? value.GetString() : null;
}
