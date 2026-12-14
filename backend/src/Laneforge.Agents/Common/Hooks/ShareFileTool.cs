using System.Buffers;
using System.Text.Json;

namespace Laneforge.Agents.Common.Hooks;

internal static class ShareFileTool
{
    public const string Name = "share_file";

    public const string Title = "Share file";

    public const string SharedText = "Shared the file with the user.";

    public const string Instructions =
        "Use share_file to hand the user a file you produced, such as a report, image or export, "
        + "especially when it lives outside the repository.";

    public const string Description =
        "Hand a file to the user in the Laneforge app. Use it for deliverables such as reports, images or exports, "
        + "especially outside the repository. Images show inline; other files open in their default app.";

    public const string SessionStartHint =
        "When you produce a deliverable for the user outside the repository, such as a report, image or export, "
        + "hand it over with the Laneforge share_file tool and its path.";

    public static void WriteDefinition(Utf8JsonWriter writer)
    {
        writer.WriteStartObject();
        writer.WriteString("name"u8, Name);
        writer.WriteString("title"u8, Title);
        writer.WriteString("description"u8, Description);
        writer.WriteStartObject("inputSchema"u8);
        writer.WriteString("type"u8, "object"u8);
        writer.WriteStartObject("properties"u8);
        WriteStringProperty(writer, "path", "Absolute path, or a path relative to the session folder.");
        WriteStringProperty(writer, "caption", "Optional short note shown with the file.");
        writer.WriteEndObject();
        writer.WriteStartArray("required"u8);
        writer.WriteStringValue("path"u8);
        writer.WriteEndArray();
        writer.WriteBoolean("additionalProperties"u8, false);
        writer.WriteEndObject();
        writer.WriteStartObject("outputSchema"u8);
        writer.WriteString("type"u8, "object"u8);
        writer.WriteStartObject("properties"u8);
        WriteStringProperty(writer, "mediaId", "ID of the shared file in Laneforge.");
        writer.WriteEndObject();
        writer.WriteStartArray("required"u8);
        writer.WriteStringValue("mediaId"u8);
        writer.WriteEndArray();
        writer.WriteEndObject();
        writer.WriteStartObject("annotations"u8);
        writer.WriteString("title"u8, Title);
        writer.WriteBoolean("readOnlyHint"u8, true);
        writer.WriteBoolean("destructiveHint"u8, false);
        writer.WriteBoolean("openWorldHint"u8, false);
        writer.WriteEndObject();
        writer.WriteStartObject("_meta"u8);
        writer.WriteBoolean("anthropic/alwaysLoad"u8, true);
        writer.WriteEndObject();
        writer.WriteEndObject();
    }

    public static void WriteResult(IBufferWriter<byte> output, string text, Guid? mediaId)
    {
        using var writer = new Utf8JsonWriter(output);
        writer.WriteStartObject();
        writer.WriteStartArray("content"u8);
        writer.WriteStartObject();
        writer.WriteString("type"u8, "text"u8);
        writer.WriteString("text"u8, text);
        writer.WriteEndObject();
        writer.WriteEndArray();
        if (mediaId is { } id)
        {
            writer.WriteStartObject("structuredContent"u8);
            writer.WriteString("mediaId"u8, id);
            writer.WriteEndObject();
        }

        writer.WriteBoolean("isError"u8, mediaId is null);
        writer.WriteEndObject();
    }

    private static void WriteStringProperty(Utf8JsonWriter writer, string name, string description)
    {
        writer.WriteStartObject(name);
        writer.WriteString("type"u8, "string"u8);
        writer.WriteString("description"u8, description);
        writer.WriteEndObject();
    }
}
