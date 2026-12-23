namespace Laneforge.Contracts.AgentCatalog.Models;

public enum AgentHookInstallStatusContract
{
    Installed,
    NotInstalled,
    Outdated,
    Untrusted,
    CliMissing,
    CheckFailed
}
