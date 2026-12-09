namespace Laneforge.Contracts.Features.Plugins.Models;

public enum PluginStatusContract
{
    Checking,
    Installed,
    NotInstalled,
    HooksUntrusted,
    CliMissing,
    CheckFailed
}
