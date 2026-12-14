namespace Laneforge.Agents.Exceptions;

public sealed class AttachmentRejectedException(string name, string reason)
    : LaneforgeException(LaneforgeErrorKind.Invalid, "Attachment rejected", AgentsErrorCodes.AttachmentRejected, $"Attachment '{name}' was rejected: {reason}")
{
    public string Name { get; } = name;
    public string Reason { get; } = reason;
}
