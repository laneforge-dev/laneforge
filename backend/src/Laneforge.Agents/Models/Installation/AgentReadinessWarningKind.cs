namespace Laneforge.Agents.Models.Installation;

[EnumText]
public enum AgentReadinessWarningKind
{
    [Text("sign-in-expires-soon")] SignInExpiresSoon,
    [Text("api-key-billing")] ApiKeyBilling,
    [Text("daemon-not-running")] DaemonNotRunning,
    [Text("daemon-outdated")] DaemonOutdated,
    [Text("daemon-signed-out")] DaemonSignedOut,
    [Text("hooks-not-executable")] HooksNotExecutable
}
