namespace Laneforge.Contracts.Live.Models;

[EnumText]
public enum LauncherPhase
{
    [Text("running")] Running,
    [Text("exited")] Exited,
    [Text("return")] Return
}
