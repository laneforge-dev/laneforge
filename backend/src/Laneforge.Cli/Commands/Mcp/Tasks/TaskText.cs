using System.Globalization;
using System.Text;

namespace Laneforge.Cli.Commands.Mcp.Tasks;

internal static class TaskText
{
    public static string Render(JsonElement task)
    {
        var text = new StringBuilder();
        var description = Text(task, "description") ?? string.Empty;
        text.Append(Key(task)).Append(' ').Append(Text(task, "title") ?? string.Empty).Append('\n');
        text.Append("Status: ").Append(Text(task, "status") ?? "unknown")
            .Append(" | Priority: ").Append(Text(task, "priority") ?? "none")
            .Append(" | Revision: ").Append(Number(task, "revision") ?? "0").Append('\n');
        AppendLabels(text, task);
        if (Property(task, "issue") is { ValueKind: JsonValueKind.Object } issue)
        {
            text.Append("GitHub issue: #").Append(Number(issue, "number") ?? "?").Append(' ').Append(Text(issue, "url") ?? string.Empty).Append('\n');
        }

        text.Append("\nDescription:\n").Append(description.Length == 0 ? "(empty)" : description).Append('\n');
        AppendChecklist(text, description);
        AppendAttachments(text, task);
        return text.ToString();
    }

    public static string Key(JsonElement task) =>
        Text(task, "key") is { Length: > 0 } key ? key : "#" + (Number(task, "number") ?? "?");

    private static void AppendLabels(StringBuilder text, JsonElement task)
    {
        if (Property(task, "labels") is not { ValueKind: JsonValueKind.Array } labels || labels.GetArrayLength() == 0)
        {
            return;
        }

        text.Append("Labels: ");
        var first = true;
        foreach (var label in labels.EnumerateArray())
        {
            var name = label.ValueKind == JsonValueKind.String ? label.GetString() : Text(label, "name");
            if (name is null)
            {
                continue;
            }

            text.Append(first ? string.Empty : ", ").Append(name);
            first = false;
        }

        text.Append('\n');
    }

    private static void AppendChecklist(StringBuilder text, string description)
    {
        var items = TaskChecklist.Read(description);
        if (items.Count == 0)
        {
            return;
        }

        var done = 0;
        foreach (var item in items)
        {
            done += item.Checked ? 1 : 0;
        }

        text.Append("\nChecklist (").Append(done).Append('/').Append(items.Count).Append(" done, use the index with task_check_item):\n");
        foreach (var item in items)
        {
            text.Append(item.Index.ToString(CultureInfo.InvariantCulture)).Append(". [").Append(item.Checked ? 'x' : ' ').Append("] ").Append(item.Text).Append('\n');
        }
    }

    private static void AppendAttachments(StringBuilder text, JsonElement task)
    {
        if (Property(task, "attachments") is not { ValueKind: JsonValueKind.Array } attachments || attachments.GetArrayLength() == 0)
        {
            return;
        }

        text.Append("\nAttachments:\n");
        foreach (var attachment in attachments.EnumerateArray())
        {
            text.Append("- ").Append(Text(attachment, "name") ?? Text(attachment, "fileName") ?? "file");
            if (Text(attachment, "id") is { } id)
            {
                text.Append(" (attachment:").Append(id).Append(')');
            }

            text.Append('\n');
        }
    }

    private static JsonElement? Property(JsonElement element, string name) =>
        element.ValueKind == JsonValueKind.Object && element.TryGetProperty(name, out var value) ? value : null;

    private static string? Text(JsonElement element, string name) =>
        Property(element, name) is { ValueKind: JsonValueKind.String } value ? value.GetString() : null;

    private static string? Number(JsonElement element, string name) =>
        Property(element, name) is { ValueKind: JsonValueKind.Number } value ? value.GetRawText() : null;
}
