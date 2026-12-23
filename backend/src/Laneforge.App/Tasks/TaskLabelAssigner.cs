using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Tasks.Models;
using Laneforge.App.Tasks.Persistence;

namespace Laneforge.App.Tasks;

[ScopedService]
internal sealed class TaskLabelAssigner
{
    public const string DefaultColor = "#6B7280";

    public async Task AssignAsync(IUnitOfWork work, TaskItemRecord task, IReadOnlyList<string> requested, bool replace, CancellationToken cancellationToken)
    {
        var existing = await work.Store.TaskLabels.ForRepositoryAsync(task.RepositoryId, cancellationToken);
        var wanted = new HashSet<Guid>();
        foreach (var value in requested)
        {
            var name = value.Trim();
            if (name.Length == 0)
            {
                continue;
            }

            var label = Find(existing, name, task.RepositoryId);
            if (label is null)
            {
                label = new TaskLabelRecord
                {
                    Id = Guid.CreateVersion7(),
                    RepositoryId = task.RepositoryId,
                    Name = name,
                    Color = DefaultColor
                };
                work.Store.TaskLabels.Add(label);
                existing = [.. existing, label];
            }

            wanted.Add(label.Id);
        }

        var current = await work.Store.TaskLabelAssignments.ForTaskAsync(task.Id, cancellationToken);
        foreach (var assignment in current)
        {
            if (!wanted.Remove(assignment.LabelId) && replace)
            {
                work.Store.TaskLabelAssignments.Remove(assignment);
            }
        }

        foreach (var labelId in wanted)
        {
            work.Store.TaskLabelAssignments.Add(new TaskLabelAssignmentRecord { TaskId = task.Id, LabelId = labelId });
        }
    }

    private static TaskLabelRecord? Find(IReadOnlyList<TaskLabelRecord> labels, string value, Guid repositoryId)
    {
        var isId = Guid.TryParse(value, out var id);
        foreach (var label in labels)
        {
            if (label.RepositoryId == repositoryId && ((isId && label.Id == id) || string.Equals(label.Name, value, StringComparison.Ordinal)))
            {
                return label;
            }
        }

        foreach (var label in labels)
        {
            if (label.RepositoryId == repositoryId && string.Equals(label.Name, value, StringComparison.OrdinalIgnoreCase))
            {
                return label;
            }
        }

        return null;
    }
}
