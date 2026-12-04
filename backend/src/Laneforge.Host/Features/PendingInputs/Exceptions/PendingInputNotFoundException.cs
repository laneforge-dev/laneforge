using System.Net;

namespace Laneforge.Host.Features.PendingInputs.Exceptions;

internal sealed class PendingInputNotFoundException(Guid pendingInputId)
    : LaneforgeHostException(
        "Request not found",
        $"No open request with ID '{pendingInputId}' exists. It may have been answered or the agent may have ended.",
        ErrorCodes.PendingInputNotFound,
        HttpStatusCode.NotFound);
