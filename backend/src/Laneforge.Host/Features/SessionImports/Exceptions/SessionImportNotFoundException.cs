using System.Net;

namespace Laneforge.Host.Features.SessionImports.Exceptions;

internal sealed class SessionImportNotFoundException(string externalSessionId)
    : LaneforgeHostException(
        "Session not found",
        $"No agent log of the last 30 days belongs to session '{externalSessionId}'.",
        ErrorCodes.SessionImportNotFound,
        HttpStatusCode.NotFound);
