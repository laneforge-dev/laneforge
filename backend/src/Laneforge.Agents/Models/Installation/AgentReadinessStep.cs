namespace Laneforge.Agents.Models.Installation;

[EnumText]
public enum AgentReadinessStep
{
    [Text("executable")] Executable,
    [Text("version")] Version,
    [Text("sign-in")] SignIn,
    [Text("hooks")] Hooks
}
