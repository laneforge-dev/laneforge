using System.Net;

namespace Laneforge.Host.Features.LiveSessions.Exceptions;

internal sealed class HookSessionNotImportedException(string externalSessionId)
    : LaneforgeHostException(
        "Session not imported",
        $"Session '{externalSessionId}' was not started in Laneforge or imported into it.",
        ErrorCodes.HookSessionNotImported,
        HttpStatusCode.NotFound);
