namespace Laneforge.App.Workspaces.Lanes.Models;

[EnumText]
internal enum LaneStatus
{
    [Text("publishing")] Publishing,
    [Text("ready")] Ready,
    [Text("deleting")] Deleting,
    [Text("deleted")] Deleted
}
