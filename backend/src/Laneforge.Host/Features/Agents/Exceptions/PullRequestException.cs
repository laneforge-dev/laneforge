using System.Net;

namespace Laneforge.Host.Features.Agents.Exceptions;

internal sealed class PullRequestException(string title, string message, string errorCode, HttpStatusCode statusCode)
    : LaneforgeHostException(title, message, errorCode, statusCode);
