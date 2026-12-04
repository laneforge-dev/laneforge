using System.Net;

namespace Laneforge.Host.Features.Radar.Exceptions;

internal sealed class LaneNotRemovableException(string laneId, string reason)
    : LaneforgeHostException(
        "Lane can't be removed",
        $"Lane '{laneId}' can't be removed: {reason}",
        ErrorCodes.LaneNotRemovable,
        HttpStatusCode.Conflict);
