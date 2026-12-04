using System.Net;

namespace Laneforge.Host.Features.Radar.Exceptions;

internal sealed class RevisionFileNotFoundException(string sha, string path)
    : LaneforgeException(
        "File not found",
        $"'{path}' is not part of '{sha}'.",
        ErrorCodes.LaneFileNotFound,
        HttpStatusCode.NotFound);
