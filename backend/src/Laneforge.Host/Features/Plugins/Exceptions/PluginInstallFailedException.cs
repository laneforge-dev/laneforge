using System.Net;

namespace Laneforge.Host.Features.Plugins.Exceptions;

internal sealed class PluginInstallFailedException(string message)
    : LaneforgeHostException(
        "Plugin could not be installed",
        message,
        ErrorCodes.PluginInstallFailed,
        HttpStatusCode.BadGateway);
