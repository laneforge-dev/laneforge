namespace Laneforge.App.Tasks.Models;

[EnumText]
internal enum TaskItemStatus
{
    [Text("backlog")] Backlog,
    [Text("todo")] Todo,
    [Text("in-progress")] InProgress,
    [Text("review")] Review,
    [Text("done")] Done,
    [Text("cancelled")] Cancelled
}
