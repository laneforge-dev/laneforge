using Laneforge.App.Tasks.Models;

namespace Laneforge.App.Attachments.Models;

[StoreTable("task_attachments")]
internal sealed class TaskAttachmentRecord
{
    [StoreKey(Order = 0)]
    [StoreForeignKey(typeof(TaskItemRecord), OnDelete = StoreDelete.Cascade)]
    public Guid TaskId { get; set; }

    [StoreKey(Order = 1)]
    [StoreForeignKey(typeof(AttachmentRecord), OnDelete = StoreDelete.Cascade)]
    [StoreIndex]
    public Guid AttachmentId { get; set; }
}
