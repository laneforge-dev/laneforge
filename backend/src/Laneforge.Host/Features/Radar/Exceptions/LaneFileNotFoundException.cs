using System.Net;

namespace Laneforge.Host.Features.Radar.Exceptions;

internal sealed class LaneFileNotFoundException(string laneId, string path)
    : LaneforgeHostException(
        "File not found",
        $"'{path}' exists neither at the merge base nor in lane '{laneId}'.",
        ErrorCodes.LaneFileNotFound,
        HttpStatusCode.NotFound);
