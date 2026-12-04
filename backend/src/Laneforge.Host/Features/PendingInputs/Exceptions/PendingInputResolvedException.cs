using System.Net;

namespace Laneforge.Host.Features.PendingInputs.Exceptions;

internal sealed class PendingInputResolvedException(Guid pendingInputId)
    : LaneforgeHostException(
        "Already answered",
        $"The request '{pendingInputId}' was already answered or closed.",
        ErrorCodes.PendingInputResolved,
        HttpStatusCode.Conflict);
