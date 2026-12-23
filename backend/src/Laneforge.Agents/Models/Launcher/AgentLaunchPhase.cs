namespace Laneforge.Agents.Models.Launcher;

[EnumText]
public enum AgentLaunchPhase
{
    [Text("running")] Running,
    [Text("exited")] Exited,
    [Text("return")] Return
}
