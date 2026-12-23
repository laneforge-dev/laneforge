using Laneforge.App.Workspaces.Repositories.Models;

namespace Laneforge.App.Tasks.Models;

[StoreTable("tasks")]
internal sealed class TaskItemRecord
{
    public Guid Id { get; set; }

    [StoreForeignKey(typeof(RepositoryRecord), OnDelete = StoreDelete.Restrict)]
    [StoreIndex(With = [nameof(Prefix), nameof(Number)], IsUnique = true)]
    [StoreIndex(With = [nameof(IssueNodeId)], IsUnique = true)]
    public Guid RepositoryId { get; set; }

    public string? Prefix { get; set; }

    public int Number { get; set; }

    public string Title { get; set; } = "";

    public string Description { get; set; } = "";

    [StoreIndex(With = [nameof(Rank)])]
    public TaskItemStatus Status { get; set; }

    public TaskPriority Priority { get; set; }

    public string Rank { get; set; } = "";

    public long Revision { get; set; }

    public string? IssueNodeId { get; set; }

    public int? IssueNumber { get; set; }

    public string? IssueUrl { get; set; }

    public Guid? CreatedBySessionId { get; set; }

    public Guid? UpdatedBySessionId { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }

    public DateTimeOffset StatusChangedAt { get; set; }

    [StoreIndex(With = [nameof(Id)], Name = "ix_tasks_archived_at", Filter = "{ArchivedAt} IS NOT NULL AND {DeletedAt} IS NULL")]
    public DateTimeOffset? ArchivedAt { get; set; }

    [StoreIndex(With = [nameof(Id)], Name = "ix_tasks_deleted_at", Filter = "{DeletedAt} IS NOT NULL")]
    public DateTimeOffset? DeletedAt { get; set; }
}
