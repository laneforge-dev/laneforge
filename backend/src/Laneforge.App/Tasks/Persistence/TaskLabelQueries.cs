using Laneforge.App.Persistence;
using Laneforge.App.Tasks.Exceptions;
using Laneforge.App.Tasks.Models;

namespace Laneforge.App.Tasks.Persistence;

internal static class TaskLabelQueries
{
    public static async Task<TaskLabelRecord> GetAsync(this IQueryable<TaskLabelRecord> labels, Guid labelId, CancellationToken cancellationToken) =>
        await labels.FirstOrDefaultAsync(label => label.Id == labelId, cancellationToken) ?? throw new TaskLabelNotFoundException(labelId);

    public static Task<IReadOnlyList<TaskLabelRecord>> ForRepositoryAsync(this IQueryable<TaskLabelRecord> labels, Guid repositoryId, CancellationToken cancellationToken) =>
        labels.Where(label => label.RepositoryId == repositoryId).OrderBy(label => label.Name).ToListAsync(cancellationToken);

    public static async Task<IReadOnlyList<TaskLabelRecord>> ByIdsAsync(this IQueryable<TaskLabelRecord> labels, IReadOnlyList<Guid> ids, CancellationToken cancellationToken)
    {
        if (ids.Count == 0)
        {
            return [];
        }

        var list = new List<Guid>(ids);
        return await labels.Where(label => list.Contains(label.Id)).ToListAsync(cancellationToken);
    }

    public static Task<bool> NameTakenAsync(this IQueryable<TaskLabelRecord> labels, Guid repositoryId, string name, Guid excluded, CancellationToken cancellationToken) =>
        labels.AnyAsync(label => label.RepositoryId == repositoryId && label.Name == name && label.Id != excluded, cancellationToken);

    public static Task<IReadOnlyList<TaskLabelAssignmentRecord>> ForLabelAsync(this IQueryable<TaskLabelAssignmentRecord> assignments, Guid labelId, CancellationToken cancellationToken) =>
        assignments.Where(assignment => assignment.LabelId == labelId).ToListAsync(cancellationToken);

    public static Task<IReadOnlyList<TaskLabelAssignmentRecord>> ForTaskAsync(this IQueryable<TaskLabelAssignmentRecord> assignments, Guid taskId, CancellationToken cancellationToken) =>
        assignments.Where(assignment => assignment.TaskId == taskId).ToListAsync(cancellationToken);
}
