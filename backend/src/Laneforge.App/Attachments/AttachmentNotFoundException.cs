namespace Laneforge.App.Attachments;

internal sealed class AttachmentNotFoundException(Guid attachmentId)
    : LaneforgeException(LaneforgeErrorKind.NotFound, "Attachment not found", ErrorCodes.AttachmentNotFound, $"No attachment with ID '{attachmentId}' exists.", null)
{
    public override IReadOnlyDictionary<string, string> Values { get; } = new ErrorValues { { "attachmentId", attachmentId } };
}
