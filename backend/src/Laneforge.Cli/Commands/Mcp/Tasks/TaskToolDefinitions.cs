using Laneforge.Agents.Common.Hooks;

namespace Laneforge.Cli.Commands.Mcp.Tasks;

internal static class TaskToolDefinitions
{
    public static readonly string[] Priorities = ["none", "urgent", "high", "medium", "low"];

    public static bool Handles(string? name) =>
        name is TaskToolNames.Read or TaskToolNames.CheckItem or TaskToolNames.Update or TaskToolNames.Create or TaskToolNames.Attach;

    public static void Write(Utf8JsonWriter writer)
    {
        Tool(writer, TaskToolNames.Read, "Read task",
            "Read the Laneforge task of this lane: key, status, description, checklist items with their index, attachments and the revision to pass to task_update.",
            true, false, _ => { }, []);
        Tool(writer, TaskToolNames.CheckItem, "Check task item",
            "Tick or untick one checklist item of this lane's task. Take the index from task_read.",
            false, false, properties =>
            {
                Property(properties, "index", "integer", "Zero-based index of the checklist item, as task_read lists it.");
                Property(properties, "checked", "boolean", "True to tick the item, false to untick it.");
            }, ["index", "checked"]);
        Tool(writer, TaskToolNames.Update, "Update task",
            "Replace the title and/or the Markdown description of this lane's task. Pass the revision from task_read; if the task changed meanwhile, the current version comes back instead.",
            false, true, properties =>
            {
                Property(properties, "title", "string", "New title. Omit to keep the current one.");
                Property(properties, "description", "string", "New full Markdown description. Omit to keep the current one.");
                Property(properties, "revision", "integer", "Revision of the task you read.");
            }, ["revision"]);
        Tool(writer, TaskToolNames.Create, "Create task",
            "Create a new task in the backlog of this lane's repository, for follow-up work you found.",
            false, false, properties =>
            {
                Property(properties, "title", "string", "Short title.");
                Property(properties, "description", "string", "Markdown description. Use - [ ] lines for a checklist.");
                properties.WriteStartObject("priority"u8);
                properties.WriteString("type"u8, "string"u8);
                properties.WriteStartArray("enum"u8);
                foreach (var priority in Priorities)
                {
                    properties.WriteStringValue(priority);
                }

                properties.WriteEndArray();
                properties.WriteString("description"u8, "Optional priority, none by default.");
                properties.WriteEndObject();
                properties.WriteStartObject("labels"u8);
                properties.WriteString("type"u8, "array"u8);
                properties.WriteStartObject("items"u8);
                properties.WriteString("type"u8, "string"u8);
                properties.WriteEndObject();
                properties.WriteString("description"u8, "Optional label names of the repository.");
                properties.WriteEndObject();
            }, ["title", "description"]);
        Tool(writer, TaskToolNames.Attach, "Attach file to task",
            "Attach a file from the lane worktree to this lane's task. With inline, an image is also shown in the description.",
            false, false, properties =>
            {
                Property(properties, "path", "string", "Absolute path, or a path relative to the session folder.");
                Property(properties, "inline", "boolean", "Also append an image reference to the description.");
            }, ["path"]);
    }

    private static void Tool(
        Utf8JsonWriter writer,
        string name,
        string title,
        string description,
        bool readOnly,
        bool destructive,
        Action<Utf8JsonWriter> writeProperties,
        string[] required)
    {
        writer.WriteStartObject();
        writer.WriteString("name"u8, name);
        writer.WriteString("title"u8, title);
        writer.WriteString("description"u8, description);
        writer.WriteStartObject("inputSchema"u8);
        writer.WriteString("type"u8, "object"u8);
        writer.WriteStartObject("properties"u8);
        writeProperties(writer);
        writer.WriteEndObject();
        writer.WriteStartArray("required"u8);
        foreach (var property in required)
        {
            writer.WriteStringValue(property);
        }

        writer.WriteEndArray();
        writer.WriteBoolean("additionalProperties"u8, false);
        writer.WriteEndObject();
        writer.WriteStartObject("annotations"u8);
        writer.WriteString("title"u8, title);
        writer.WriteBoolean("readOnlyHint"u8, readOnly);
        writer.WriteBoolean("destructiveHint"u8, destructive);
        writer.WriteBoolean("openWorldHint"u8, false);
        writer.WriteEndObject();
        writer.WriteEndObject();
    }

    private static void Property(Utf8JsonWriter writer, string name, string type, string description)
    {
        writer.WriteStartObject(name);
        writer.WriteString("type"u8, type);
        writer.WriteString("description"u8, description);
        writer.WriteEndObject();
    }
}
