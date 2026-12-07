using System.Net;

namespace Laneforge.Host.Features.Attachments.Exceptions;

internal sealed class AttachmentNotFoundException(Guid attachmentId)
    : LaneforgeHostException(
        "Attachment not found",
        $"No attachment with ID '{attachmentId}' exists.",
        ErrorCodes.AttachmentNotFound,
        HttpStatusCode.NotFound);
