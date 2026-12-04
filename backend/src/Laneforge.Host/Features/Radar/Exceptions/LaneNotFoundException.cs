using System.Net;

namespace Laneforge.Host.Features.Radar.Exceptions;

internal sealed class LaneNotFoundException(Guid repositoryId, string laneId)
    : LaneforgeException(
        "Lane not found",
        $"Repository '{repositoryId}' has no lane '{laneId}'.",
        ErrorCodes.LaneNotFound,
        HttpStatusCode.NotFound);
