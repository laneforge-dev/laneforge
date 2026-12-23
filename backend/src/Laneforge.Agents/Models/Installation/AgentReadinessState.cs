namespace Laneforge.Agents.Models.Installation;

[EnumText]
public enum AgentReadinessState
{
    [Text("ready")] Ready,
    [Text("warning")] Warning,
    [Text("not-ready")] NotReady,
    [Text("check-failed")] CheckFailed
}
