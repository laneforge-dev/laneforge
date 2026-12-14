namespace Laneforge.Agents.Codex.AppServer;

internal enum CodexMethod
{
    Unknown,
    TurnStarted,
    TurnCompleted,
    ItemStarted,
    ItemCompleted,
    ThreadTokenUsageUpdated,
    Error,
    AccountRateLimitsUpdated,
    ThreadStatusChanged,
    ThreadClosed,
    CommandExecutionRequestApproval,
    FileChangeRequestApproval,
    PermissionsRequestApproval,
    ApplyPatchApproval,
    ExecCommandApproval
}
