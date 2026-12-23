namespace Laneforge.Agents.Exceptions;

public static class AgentsErrorCodes
{
    public const string Unknown = "Agent.Unknown";
    public const string Unavailable = "Agent.Unavailable";
    public const string LiveUnavailable = "Agent.LiveUnavailable";
    public const string StartFailed = "Agent.StartFailed";
    public const string SendFailed = "Agent.SendFailed";
    public const string ProtocolError = "Agent.ProtocolError";
    public const string TurnFailed = "Agent.TurnFailed";
    public const string ResumeFailed = "Agent.ResumeFailed";
    public const string RetryScheduled = "Agent.RetryScheduled";
    public const string ProcessExited = "Agent.ProcessExited";
    public const string ConnectionClosed = "Agent.ConnectionClosed";
    public const string ApprovalUnsupported = "Agent.ApprovalUnsupported";
    public const string EventUnreadable = "Agent.EventUnreadable";
    public const string InputClosed = "PendingInput.Resolved";
    public const string AttachmentRejected = "Attachment.Rejected";
    public const string TranscriptNotDeleted = "LaneDeletion.TranscriptNotDeleted";
    public const string HookInvalidPayload = "Hook.InvalidPayload";
    public const string HookUnsupported = "Hook.Unsupported";
    public const string HookInstallFailed = "Plugin.InstallFailed";
}
