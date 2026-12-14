namespace Laneforge.App.Workspaces.Lanes.Models;

[EnumText]
internal enum LaneDeletionMode
{
    [Text("now")] Now,
    [Text("when-idle")] WhenIdle
}
