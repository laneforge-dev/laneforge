using System.Text;
using Laneforge.App.Attachments.Models;
using Laneforge.App.Tasks.Attachments;

namespace Laneforge.App.Tasks.StartLane;

internal static class TaskPrompt
{
    private const string Separator = "\n\n---\n\n";

    public static string Build(string? key, string title, string description, IReadOnlyList<LinkedAttachment> attachments, string? instructions)
    {
        var prompt = new StringBuilder();
        AppendTask(prompt, new TaskPromptPart(key, title, description), Names(attachments));
        AppendSection(prompt, "\n\n", instructions);
        return prompt.ToString();
    }

    public static string Build(IReadOnlyList<TaskPromptPart> tasks, IReadOnlyList<LinkedAttachment> attachments, string? instructions)
    {
        if (tasks.Count == 1)
        {
            return Build(tasks[0].Key, tasks[0].Title, tasks[0].Description, attachments, instructions);
        }

        var names = Names(attachments);
        var prompt = new StringBuilder();
        for (var index = 0; index < tasks.Count; index++)
        {
            if (index > 0)
            {
                prompt.Append(Separator);
            }

            AppendTask(prompt, tasks[index], names);
        }

        AppendSection(prompt, Separator, instructions);
        return prompt.ToString();
    }

    private static Dictionary<Guid, string> Names(IReadOnlyList<LinkedAttachment> attachments)
    {
        var names = new Dictionary<Guid, string>(attachments.Count);
        foreach (var attachment in attachments)
        {
            names[attachment.Id] = attachment.Name;
        }

        return names;
    }

    private static void AppendTask(StringBuilder prompt, TaskPromptPart task, Dictionary<Guid, string> names)
    {
        prompt.Append("Task ");
        if (task.Key is not null)
        {
            prompt.Append(task.Key).Append(": ");
        }

        prompt.Append(task.Title.Trim());
        AppendSection(prompt, "\n\n", TaskAttachmentReferences.ReplaceWithNames(task.Description, names));
    }

    private static void AppendSection(StringBuilder prompt, string separator, string? section)
    {
        if (section is { } text && !string.IsNullOrWhiteSpace(text))
        {
            prompt.Append(separator).Append(text.Trim());
        }
    }
}
