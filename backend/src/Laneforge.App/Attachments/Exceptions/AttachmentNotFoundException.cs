namespace Laneforge.App.Attachments.Exceptions;

public sealed class AttachmentNotFoundException(Guid attachmentId)
    : LaneforgeException(LaneforgeErrorKind.NotFound, "Attachment not found", ErrorCodes.AttachmentNotFound, $"Attachment '{attachmentId}' was not found.")
{
    public Guid AttachmentId { get; } = attachmentId;
}
