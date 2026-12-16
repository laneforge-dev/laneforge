namespace Laneforge.Agents.Exceptions;

[EnumText]
public enum AgentFailureReason
{
    [Text("process-not-started")] ProcessNotStarted,
    [Text("process-not-running")] ProcessNotRunning,
    [Text("connection-closed")] ConnectionClosed,
    [Text("timed-out")] TimedOut,
    [Text("rejected")] Rejected,
    [Text("session-missing")] SessionMissing,
    [Text("unknown-answer")] UnknownAnswer,
    [Text("plugin-files-missing")] PluginFilesMissing,
    [Text("command-missing")] CommandMissing,
    [Text("command-failed")] CommandFailed,
    [Text("daemon-unavailable")] DaemonUnavailable
}
