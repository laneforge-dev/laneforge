using System.Buffers;
using System.Text;
using Laneforge.Cli.Abstraction.Mcp;
using Laneforge.Contracts.Features.Share.Endpoints.ShareFile;

namespace Laneforge.Cli.Features.Mcp;

[SingletonService]
internal sealed class McpServer(IShareFileClient shares)
{
    public const string ShareFileToolName = "share_file";

    private const string LatestProtocolVersion = "2025-11-25";
    private const int ParseError = -32700;
    private const int InvalidRequest = -32600;
    private const int MethodNotFound = -32601;
    private const int InvalidParams = -32602;

    private const string Instructions =
        "Use share_file to hand the user a file you produced, such as a report, image or export, "
        + "especially when it lives outside the repository.";

    private const string ToolDescription =
        "Hand a file to the user in the Laneforge app. Use it for deliverables such as reports, images or exports, "
        + "especially outside the repository. Images show inline; other files open in their default app.";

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
        if (Text(parameters, "name") is not ShareFileToolName)
        {
            return Error(id, InvalidParams, $"Unknown tool: {Text(parameters, "name")}");
        }

        var arguments = Property(parameters, "arguments");
        if (Text(arguments, "path") is not { } path || string.IsNullOrWhiteSpace(path))
        {
            return ToolError(id, "path is required.");
        }

        var meta = Property(parameters, "_meta");
        var request = new ShareFileRequest(
            context.Vendor,
            path,
            Text(arguments, "caption") is { Length: > 0 } caption ? caption : null,
            context.Cwd,
            Text(meta, "claudecode/toolUseId"),
            Text(meta, "threadId") ?? Text(Property(meta, "x-codex-turn-metadata"), "thread_id") ?? Text(meta, "sessionId"),
            context.EnvironmentSessionId,
            context.ParentProcessId);
        try
        {
            var shared = await shares.ShareAsync(request, cancellationToken);
            return Result(id, writer => WriteToolResult(writer, $"Shared {shared.Name} with the user.", shared.MediaId));
        }
        catch (HostNotRunningException)
        {
            return ToolError(id, "Laneforge is not running. Start the Laneforge app, then call share_file again.");
        }
        catch (HostRequestFailedException exception)
        {
            return ToolError(id, exception.Message);
        }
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
        writer.WriteString("instructions", Instructions);
        writer.WriteEndObject();
    }

    private static void WriteTools(Utf8JsonWriter writer)
    {
        writer.WriteStartObject();
        writer.WriteStartArray("tools");
        writer.WriteStartObject();
        writer.WriteString("name", ShareFileToolName);
        writer.WriteString("title", "Share file");
        writer.WriteString("description", ToolDescription);
        writer.WriteStartObject("inputSchema");
        writer.WriteString("type", "object");
        writer.WriteStartObject("properties");
        WriteStringProperty(writer, "path", "Absolute path, or a path relative to the session folder.");
        WriteStringProperty(writer, "caption", "Optional short note shown with the file.");
        writer.WriteEndObject();
        writer.WriteStartArray("required");
        writer.WriteStringValue("path");
        writer.WriteEndArray();
        writer.WriteBoolean("additionalProperties", false);
        writer.WriteEndObject();
        writer.WriteStartObject("outputSchema");
        writer.WriteString("type", "object");
        writer.WriteStartObject("properties");
        WriteStringProperty(writer, "mediaId", "ID of the shared file in Laneforge.");
        writer.WriteEndObject();
        writer.WriteStartArray("required");
        writer.WriteStringValue("mediaId");
        writer.WriteEndArray();
        writer.WriteEndObject();
        writer.WriteStartObject("annotations");
        writer.WriteString("title", "Share file");
        writer.WriteBoolean("readOnlyHint", true);
        writer.WriteBoolean("destructiveHint", false);
        writer.WriteBoolean("openWorldHint", false);
        writer.WriteEndObject();
        writer.WriteStartObject("_meta");
        writer.WriteBoolean("anthropic/alwaysLoad", true);
        writer.WriteEndObject();
        writer.WriteEndObject();
        writer.WriteEndArray();
        writer.WriteEndObject();
    }

    private static void WriteStringProperty(Utf8JsonWriter writer, string name, string description)
    {
        writer.WriteStartObject(name);
        writer.WriteString("type", "string");
        writer.WriteString("description", description);
        writer.WriteEndObject();
    }

    private static void WriteToolResult(Utf8JsonWriter writer, string text, Guid? mediaId)
    {
        writer.WriteStartObject();
        writer.WriteStartArray("content");
        writer.WriteStartObject();
        writer.WriteString("type", "text");
        writer.WriteString("text", text);
        writer.WriteEndObject();
        writer.WriteEndArray();
        if (mediaId is { } id)
        {
            writer.WriteStartObject("structuredContent");
            writer.WriteString("mediaId", id);
            writer.WriteEndObject();
        }

        writer.WriteBoolean("isError", mediaId is null);
        writer.WriteEndObject();
    }

    private static void WriteEmpty(Utf8JsonWriter writer)
    {
        writer.WriteStartObject();
        writer.WriteEndObject();
    }

    private static byte[] ToolError(JsonElement? id, string message) =>
        Result(id, writer => WriteToolResult(writer, message, null));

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
