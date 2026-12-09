using System.Net;

namespace Laneforge.Host.Features.Share.Exceptions;

internal sealed class SharedFileNotRegularException(string path)
    : LaneforgeHostException(
        "Not a regular file",
        $"'{path}' is not a regular file. Share a single file, not a folder.",
        ErrorCodes.ShareNotRegularFile,
        HttpStatusCode.BadRequest);
