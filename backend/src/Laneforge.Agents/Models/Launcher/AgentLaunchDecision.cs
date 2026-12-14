namespace Laneforge.Agents.Models.Launcher;

[EnumText]
public enum AgentLaunchDecision
{
    [Text("run")] Run,
    [Text("stop")] Stop,
    [Text("moved")] Moved,
    [Text("returned")] Returned,
    [Text("busy")] Busy,
    [Text("blocked")] Blocked
}
