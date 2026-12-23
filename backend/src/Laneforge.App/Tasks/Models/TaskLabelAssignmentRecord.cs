namespace Laneforge.App.Tasks.Models;

[StoreTable("task_labels")]
internal sealed class TaskLabelAssignmentRecord
{
    [StoreKey(Order = 0)]
    [StoreForeignKey(typeof(TaskItemRecord), OnDelete = StoreDelete.Cascade)]
    public Guid TaskId { get; set; }

    [StoreKey(Order = 1)]
    [StoreForeignKey(typeof(TaskLabelRecord), OnDelete = StoreDelete.Cascade)]
    [StoreIndex]
    public Guid LabelId { get; set; }
}
