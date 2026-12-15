namespace Laneforge.Contracts.Workspaces.Models;

[EnumText]
public enum LaneDeletionStatus
{
    [Text("waiting")] Waiting,
    [Text("deleting")] Deleting
}
