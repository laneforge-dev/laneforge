namespace Laneforge.Contracts.Workspaces.Models;

[EnumText]
public enum LaneDeletionMode
{
    [Text("now")] Now,
    [Text("when-idle")] WhenIdle
}
