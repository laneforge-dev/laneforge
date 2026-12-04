using System.Net;

namespace Laneforge.Host.Features.LiveSessions.Exceptions;

internal sealed class HookWaitSupersededException(string externalSessionId)
    : LaneforgeHostException(
        "Wait superseded",
        $"A newer wait for session '{externalSessionId}' replaced this one.",
        ErrorCodes.HookWaitSuperseded,
        HttpStatusCode.Gone);
