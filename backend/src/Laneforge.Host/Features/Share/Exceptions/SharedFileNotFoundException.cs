using System.Net;

namespace Laneforge.Host.Features.Share.Exceptions;

internal sealed class SharedFileNotFoundException(string message)
    : LaneforgeHostException(
        "File not found",
        message,
        ErrorCodes.ShareFileNotFound,
        HttpStatusCode.NotFound);
