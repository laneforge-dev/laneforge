using System.Net;

namespace Laneforge.Host.Features.Media.Exceptions;

internal sealed class MediaNotFoundException(Guid mediaId)
    : LaneforgeHostException(
        "Media not found",
        $"No media with ID '{mediaId}' exists for this agent.",
        ErrorCodes.MediaNotFound,
        HttpStatusCode.NotFound);
