using System.Net;

namespace Laneforge.Host.Features.LaneGit.Exceptions;

internal sealed class PullRequestException(string title, string message, string errorCode, HttpStatusCode statusCode)
    : LaneforgeHostException(title, message, errorCode, statusCode);
