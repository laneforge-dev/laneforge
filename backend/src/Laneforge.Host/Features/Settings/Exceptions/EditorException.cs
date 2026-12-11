using System.Net;

namespace Laneforge.Host.Features.Settings.Exceptions;

internal sealed class EditorException(string title, string message, string errorCode)
    : LaneforgeHostException(title, message, errorCode, HttpStatusCode.FailedDependency);
