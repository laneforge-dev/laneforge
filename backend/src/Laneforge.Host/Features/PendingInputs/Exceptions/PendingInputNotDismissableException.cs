using System.Net;

namespace Laneforge.Host.Features.PendingInputs.Exceptions;

internal sealed class PendingInputNotDismissableException(Guid pendingInputId)
    : LaneforgeHostException(
        "Request needs an answer",
        $"The agent is waiting for an answer to '{pendingInputId}'. Allow or deny it instead.",
        ErrorCodes.PendingInputNotDismissable,
        HttpStatusCode.Conflict);
