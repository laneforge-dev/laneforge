namespace Laneforge.App.Attachments;

internal sealed class AttachmentRejectedException(string message)
    : LaneforgeException(LaneforgeErrorKind.Invalid, "Attachment rejected", ErrorCodes.AttachmentRejected, message, null)
{
    public static AttachmentRejectedException TooLarge(string fileName) =>
        new($"{fileName} is larger than {AttachmentSizes.Format(AttachmentLimits.MaxFileBytes)}, the limit for one file.");

    public static AttachmentRejectedException Empty(string fileName) => new($"{fileName} is empty.");

    public static AttachmentRejectedException NotFound() => new("An attachment was not found. Attach the file again.");

    public static AttachmentRejectedException TooMany() =>
        new($"A message can carry at most {AttachmentLimits.MaxFilesPerMessage} attachments.");

    public static AttachmentRejectedException MessageTooLarge() =>
        new($"Attachments of one message can be at most {AttachmentSizes.Format(AttachmentLimits.MaxMessageBytes)} in total.");
}
