namespace Laneforge.App.Tasks.Models;

[EnumText]
internal enum TaskPriority
{
    [Text("none")] None,
    [Text("urgent")] Urgent,
    [Text("high")] High,
    [Text("medium")] Medium,
    [Text("low")] Low
}
