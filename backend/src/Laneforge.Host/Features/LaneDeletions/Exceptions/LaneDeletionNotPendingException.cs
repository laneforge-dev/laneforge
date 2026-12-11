using System.Net;

namespace Laneforge.Host.Features.LaneDeletions.Exceptions;

internal sealed class LaneDeletionNotPendingException(string laneId)
    : LaneforgeHostException(
        "No pending deletion",
        $"Lane '{laneId}' has no deletion waiting for its agent.",
        ErrorCodes.LaneDeletionNotPending,
        HttpStatusCode.NotFound);
