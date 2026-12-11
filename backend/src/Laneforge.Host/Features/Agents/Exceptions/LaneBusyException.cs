using System.Net;

namespace Laneforge.Host.Features.Agents.Exceptions;

internal sealed class LaneBusyException(string laneName)
    : LaneforgeHostException(
        "Lane is busy",
        $"An agent is still running in lane '{laneName}'. Continue its chat or stop it first.",
        ErrorCodes.LaneBusy,
        HttpStatusCode.Conflict);
