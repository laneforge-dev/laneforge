using System.Net;
using Laneforge.Core.Abstraction.Common;

namespace Laneforge.Host.Common.Shared.Exceptions;

internal abstract class LaneforgeHostException(string title, string message, string errorCode, HttpStatusCode statusCode)
    : Exception(message), ILaneforgeException
{
    public string Title { get; init; } = title;

    public string ErrorCode { get; init; } = errorCode;

    public HttpStatusCode StatusCode { get; init; } = statusCode;
}
