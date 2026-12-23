namespace Laneforge.App.Attachments;

internal sealed class AttachmentNotFoundException(Guid attachmentId)
    : LaneforgeException(LaneforgeErrorKind.NotFound, "Attachment not found", ErrorCodes.AttachmentNotFound, "This attachment no longer exists.", null)
{
    public override IReadOnlyDictionary<string, string> Values { get; } = new ErrorValues { { "attachmentId", attachmentId } };
}
