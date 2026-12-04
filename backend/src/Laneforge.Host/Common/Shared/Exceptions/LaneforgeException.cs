using System.Net;

namespace Laneforge.Host.Common.Shared.Exceptions;

internal abstract class LaneforgeException(string title, string message, string errorCode, HttpStatusCode statusCode)
    : Exception(message)
{
    public string Title { get; init; } = title;

    public string ErrorCode { get; init; } = errorCode;

    public HttpStatusCode StatusCode { get; init; } = statusCode;
}
