using System.Net;

namespace Laneforge.Host.Features.Media.Exceptions;

internal sealed class MediaFileMissingException(Guid mediaId)
    : LaneforgeHostException(
        "File no longer exists",
        $"The file of media '{mediaId}' no longer exists.",
        ErrorCodes.MediaFileMissing,
        HttpStatusCode.Gone);
