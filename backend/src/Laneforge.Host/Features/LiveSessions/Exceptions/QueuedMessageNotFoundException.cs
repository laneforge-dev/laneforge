using System.Net;

namespace Laneforge.Host.Features.LiveSessions.Exceptions;

internal sealed class QueuedMessageNotFoundException(Guid messageId)
    : LaneforgeHostException(
        "Message not found",
        $"The queued message '{messageId}' was already delivered or does not exist.",
        ErrorCodes.AgentMessageNotFound,
        HttpStatusCode.NotFound);
