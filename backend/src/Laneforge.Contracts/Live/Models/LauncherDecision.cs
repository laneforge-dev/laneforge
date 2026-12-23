namespace Laneforge.Contracts.Live.Models;

[EnumText]
public enum LauncherDecision
{
    [Text("run")] Run,
    [Text("stop")] Stop,
    [Text("moved")] Moved,
    [Text("returned")] Returned,
    [Text("busy")] Busy,
    [Text("blocked")] Blocked
}
