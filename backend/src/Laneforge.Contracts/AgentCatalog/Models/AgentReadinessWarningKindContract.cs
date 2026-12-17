namespace Laneforge.Contracts.AgentCatalog.Models;

public enum AgentReadinessWarningKindContract
{
    SignInExpiresSoon,
    ApiKeyBilling,
    DaemonNotRunning,
    DaemonOutdated,
    DaemonSignedOut,
    HooksNotExecutable
}
