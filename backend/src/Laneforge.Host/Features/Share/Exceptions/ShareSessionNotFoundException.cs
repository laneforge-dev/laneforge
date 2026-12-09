using System.Net;

namespace Laneforge.Host.Features.Share.Exceptions;

internal sealed class ShareSessionNotFoundException()
    : LaneforgeHostException(
        "Session not found",
        "Laneforge does not know this agent session yet. Try again after the session has shown up in Laneforge.",
        ErrorCodes.ShareSessionNotFound,
        HttpStatusCode.NotFound);
