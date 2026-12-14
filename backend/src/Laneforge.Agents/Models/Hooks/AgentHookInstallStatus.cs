namespace Laneforge.Agents.Models.Hooks;

[EnumText]
public enum AgentHookInstallStatus
{
    [Text("installed")] Installed,
    [Text("not-installed")] NotInstalled,
    [Text("outdated")] Outdated,
    [Text("untrusted")] Untrusted,
    [Text("cli-missing")] CliMissing,
    [Text("check-failed")] CheckFailed
}
