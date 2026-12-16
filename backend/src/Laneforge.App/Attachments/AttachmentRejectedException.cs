using System.Globalization;
using Laneforge.Agents.Exceptions;

namespace Laneforge.App.Attachments;

internal sealed class AttachmentRejectedException(string message, AttachmentRejection rejection, string? name = null, long? limit = null)
    : LaneforgeException(LaneforgeErrorKind.Invalid, "Attachment rejected", ErrorCodes.AttachmentRejected, message, null)
{
    public override IReadOnlyDictionary<string, string> Values { get; } = new ErrorValues
    {
        { ErrorValues.Reason, rejection.ToText() },
        { "name", name },
        { "limit", limit?.ToString(CultureInfo.InvariantCulture) }
    };

    public static AttachmentRejectedException TooLarge(string fileName) =>
        new($"{fileName} is larger than {AttachmentSizes.Format(AttachmentLimits.MaxFileBytes)}, the limit for one file.", AttachmentRejection.TooLarge, fileName, AttachmentLimits.MaxFileBytes);

    public static AttachmentRejectedException Empty(string fileName) =>
        new($"{fileName} is empty.", AttachmentRejection.Empty, fileName);

    public static AttachmentRejectedException NotFound() =>
        new("An attachment was not found. Attach the file again.", AttachmentRejection.NotFound);

    public static AttachmentRejectedException TooMany() =>
        new($"A message can carry at most {AttachmentLimits.MaxFilesPerMessage} attachments.", AttachmentRejection.TooMany, limit: AttachmentLimits.MaxFilesPerMessage);

    public static AttachmentRejectedException MessageTooLarge() =>
        new($"Attachments of one message can be at most {AttachmentSizes.Format(AttachmentLimits.MaxMessageBytes)} in total.", AttachmentRejection.MessageTooLarge, limit: AttachmentLimits.MaxMessageBytes);
}
