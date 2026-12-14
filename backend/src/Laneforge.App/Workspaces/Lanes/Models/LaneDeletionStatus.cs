namespace Laneforge.App.Workspaces.Lanes.Models;

[EnumText]
internal enum LaneDeletionStatus
{
    [Text("waiting")] Waiting,
    [Text("deleting")] Deleting
}
