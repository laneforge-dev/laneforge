using System.Net;

namespace Laneforge.Host.Features.Plugins.Exceptions;

internal sealed class PluginRemoveFailedException(string message)
    : LaneforgeHostException(
        "Plugin could not be removed",
        message,
        ErrorCodes.PluginRemoveFailed,
        HttpStatusCode.BadGateway);
