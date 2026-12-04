using System.Net;

namespace Laneforge.Host.Features.Radar.Exceptions;

internal sealed class LaneRevisionNotFoundException(string kind, string sha)
    : LaneforgeException(
        $"{kind} not found",
        $"The repository has no {kind.ToLowerInvariant()} '{sha}'.",
        ErrorCodes.LaneRevisionNotFound,
        HttpStatusCode.NotFound);
