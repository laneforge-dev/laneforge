using Laneforge.App.Workspaces.Lanes.Models;

namespace Laneforge.App.Tasks.Models;

[StoreTable("task_lanes")]
internal sealed class TaskLaneRecord
{
    [StoreKey(Order = 0)]
    [StoreForeignKey(typeof(LaneRecord), OnDelete = StoreDelete.Cascade)]
    [StoreIndex(With = [nameof(Position)], IsUnique = true)]
    public Guid LaneId { get; set; }

    [StoreKey(Order = 1)]
    [StoreForeignKey(typeof(TaskItemRecord), OnDelete = StoreDelete.Cascade)]
    [StoreIndex]
    public Guid TaskId { get; set; }

    public int Position { get; set; }

    public DateTimeOffset LinkedAt { get; set; }
}
