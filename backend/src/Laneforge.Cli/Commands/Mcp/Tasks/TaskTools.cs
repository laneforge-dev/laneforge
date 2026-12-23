using System.Globalization;
using System.Net;
using System.Text;
using Laneforge.Agents.Common.Hooks;
using Laneforge.Cli.Live;
using Laneforge.Common.Abstraction.Memory;

namespace Laneforge.Cli.Commands.Mcp.Tasks;

[SingletonService]
internal sealed class TaskTools(AgentTaskClient client)
{
    private const string NotRunning = "Laneforge is not running. Start the Laneforge app, then call the task tool again.";

    public async Task<TaskToolResult> CallAsync(string name, JsonElement? arguments, AgentTaskCaller caller, CancellationToken cancellationToken)
    {
        try
        {
            return name switch
            {
                TaskToolNames.Read => await ReadAsync(caller, cancellationToken),
                TaskToolNames.CheckItem => await CheckItemAsync(arguments, caller, cancellationToken),
                TaskToolNames.Update => await UpdateAsync(arguments, caller, cancellationToken),
                TaskToolNames.Create => await CreateAsync(arguments, caller, cancellationToken),
                _ => await AttachAsync(arguments, caller, cancellationToken)
            };
        }
        catch (LiveHostNotRunningException)
        {
            return Failure(NotRunning);
        }
        catch (CliException exception)
        {
            return Failure(exception.Message);
        }
    }

    private async Task<TaskToolResult> ReadAsync(AgentTaskCaller caller, CancellationToken cancellationToken)
    {
        var response = await client.ReadAsync(caller, cancellationToken);
        return Answer(response, task => TaskText.Render(task));
    }

    private async Task<TaskToolResult> CheckItemAsync(JsonElement? arguments, AgentTaskCaller caller, CancellationToken cancellationToken)
    {
        if (Property(arguments, "index") is not { ValueKind: JsonValueKind.Number } indexValue || !indexValue.TryGetInt32(out var index) || index < 0)
        {
            return Failure("index must be a checklist index of 0 or more.");
        }

        if (Property(arguments, "checked") is not { ValueKind: JsonValueKind.True or JsonValueKind.False } checkedValue)
        {
            return Failure("checked must be true or false.");
        }

        var isChecked = checkedValue.GetBoolean();
        var response = await client.CheckItemAsync(caller, index, isChecked, cancellationToken);
        return Answer(response, task => $"{(isChecked ? "Ticked" : "Unticked")} item {index.ToString(CultureInfo.InvariantCulture)}.\n\n{TaskText.Render(task)}");
    }

    private async Task<TaskToolResult> UpdateAsync(JsonElement? arguments, AgentTaskCaller caller, CancellationToken cancellationToken)
    {
        if (Property(arguments, "revision") is not { ValueKind: JsonValueKind.Number } revisionValue || !revisionValue.TryGetInt64(out var revision))
        {
            return Failure("revision is required. Read it with task_read.");
        }

        var title = Text(arguments, "title");
        var description = Text(arguments, "description");
        if (title is null && description is null)
        {
            return Failure("Pass a title, a description or both.");
        }

        if (title is not null && string.IsNullOrWhiteSpace(title))
        {
            return Failure("title must not be empty.");
        }

        var response = await client.UpdateAsync(caller, revision, title, description, cancellationToken);
        if (response.Status == HttpStatusCode.Conflict)
        {
            using var conflict = response.Body;
            return Current(conflict) ?? Failure(Problem(response));
        }

        return Answer(response, task => $"Updated the task.\n\n{TaskText.Render(task)}");
    }

    private async Task<TaskToolResult> CreateAsync(JsonElement? arguments, AgentTaskCaller caller, CancellationToken cancellationToken)
    {
        if (Text(arguments, "title") is not { } title || string.IsNullOrWhiteSpace(title))
        {
            return Failure("title is required.");
        }

        if (Text(arguments, "description") is not { } description)
        {
            return Failure("description is required.");
        }

        var priority = Text(arguments, "priority");
        if (priority is not null && Array.IndexOf(TaskToolDefinitions.Priorities, priority) < 0)
        {
            return Failure($"priority must be one of {string.Join(", ", TaskToolDefinitions.Priorities)}.");
        }

        List<string>? labels = null;
        if (Property(arguments, "labels") is { } labelsValue)
        {
            if (labelsValue.ValueKind != JsonValueKind.Array)
            {
                return Failure("labels must be a list of label names.");
            }

            labels = [];
            foreach (var label in labelsValue.EnumerateArray())
            {
                if (label.ValueKind != JsonValueKind.String || string.IsNullOrWhiteSpace(label.GetString()))
                {
                    return Failure("labels must be a list of label names.");
                }

                labels.Add(label.GetString()!);
            }
        }

        var response = await client.CreateAsync(caller, title, description, priority, labels, cancellationToken);
        return Answer(response, task => $"Created {TaskText.Key(task)} in the backlog.\n\n{TaskText.Render(task)}");
    }

    private async Task<TaskToolResult> AttachAsync(JsonElement? arguments, AgentTaskCaller caller, CancellationToken cancellationToken)
    {
        if (Text(arguments, "path") is not { } path || string.IsNullOrWhiteSpace(path))
        {
            return Failure("path is required.");
        }

        var inline = Property(arguments, "inline") is { ValueKind: JsonValueKind.True };
        var response = await client.AttachAsync(caller, path, inline, cancellationToken);
        return Answer(response, task => $"Attached {path} to the task.\n\n{TaskText.Render(task)}");
    }

    private static TaskToolResult Answer(LiveResponse response, Func<JsonElement, string> render)
    {
        using var body = response.Body;
        if ((int)response.Status is < 200 or > 299)
        {
            return Failure(Problem(response));
        }

        if (body is null || body.Length == 0)
        {
            return Failure("Laneforge answered without a task.");
        }

        try
        {
            using var document = JsonDocument.Parse(body.Written);
            var task = Property(document.RootElement, "task") is { ValueKind: JsonValueKind.Object } wrapped ? wrapped : document.RootElement;
            return new TaskToolResult(render(task), false, Raw(task));
        }
        catch (JsonException)
        {
            return Failure("Laneforge answered with an unreadable task.");
        }
    }

    private static TaskToolResult? Current(IPooledBuffer<byte>? body)
    {
        if (body is null || body.Length == 0)
        {
            return null;
        }

        try
        {
            using var document = JsonDocument.Parse(body.Written);
            var root = document.RootElement;
            if ((Property(root, "current") ?? Property(Property(root, "extensions"), "current")) is not { ValueKind: JsonValueKind.Object } current)
            {
                return null;
            }

            var text = "The task changed since your revision, so nothing was saved. Apply your change to the current version below "
                + $"and call task_update again with revision {Property(current, "revision")?.GetRawText() ?? "?"}.\n\n{TaskText.Render(current)}";
            return new TaskToolResult(text, true, Raw(current));
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static string Problem(LiveResponse response)
    {
        var fallback = $"Laneforge answered with status {((int)response.Status).ToString(CultureInfo.InvariantCulture)}.";
        if (response.Body is not { Length: > 0 } body)
        {
            return fallback;
        }

        try
        {
            using var document = JsonDocument.Parse(body.Written);
            return Text(document.RootElement, "detail") ?? Text(document.RootElement, "title") ?? fallback;
        }
        catch (JsonException)
        {
            return fallback;
        }
    }

    private static byte[] Raw(JsonElement task) => Encoding.UTF8.GetBytes(task.GetRawText());

    private static TaskToolResult Failure(string message) => new(message, true, null);

    private static JsonElement? Property(JsonElement? element, string name) =>
        element is { ValueKind: JsonValueKind.Object } value && value.TryGetProperty(name, out var property) ? property : null;

    private static string? Text(JsonElement? element, string name) =>
        Property(element, name) is { ValueKind: JsonValueKind.String } value ? value.GetString() : null;
}
