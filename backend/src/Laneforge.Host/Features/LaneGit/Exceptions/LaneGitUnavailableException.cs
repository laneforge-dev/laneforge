using System.Net;

namespace Laneforge.Host.Features.LaneGit.Exceptions;

internal sealed class LaneGitUnavailableException(string message)
    : LaneforgeHostException("Git actions unavailable", message, ErrorCodes.LaneGitUnavailable, HttpStatusCode.Conflict);
