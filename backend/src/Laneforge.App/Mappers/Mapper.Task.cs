using Laneforge.App.Tasks.Models;
using Laneforge.Contracts.Tasks.Models;

namespace Laneforge.App.Mappers;

internal static partial class Mapper
{
    public static TaskContract Map(
        TaskItemRecord task,
        IReadOnlyList<TaskLabelContract> labels,
        IReadOnlyList<Guid> laneIds,
        IReadOnlyList<TaskAttachmentContract> attachments,
        bool needsYou,
        TaskProvenanceContract? createdBy,
        TaskProvenanceContract? updatedBy)
    {
        var checklist = TaskChecklist.Count(task.Description);
        return new TaskContract(
            task.Id,
            task.RepositoryId,
            task.Number,
            TaskKey.Compose(task.Prefix, task.Number),
            task.Title,
            task.Description,
            Map(task.Status),
            Map(task.Priority),
            task.Rank,
            task.Revision,
            labels,
            laneIds,
            attachments,
            new TaskChecklistContract(checklist.Done, checklist.Total),
            needsYou,
            task.IssueNumber is { } number ? new TaskIssueContract(number, task.IssueUrl) : null,
            createdBy,
            updatedBy,
            task.CreatedAt,
            task.UpdatedAt,
            task.StatusChangedAt,
            task.ArchivedAt,
            task.DeletedAt);
    }
}
