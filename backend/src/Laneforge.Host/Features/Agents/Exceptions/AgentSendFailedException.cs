using System.Net;

namespace Laneforge.Host.Features.Agents.Exceptions;

internal sealed class AgentSendFailedException(string cause)
    : LaneforgeHostException(
        "Message could not be sent",
        cause,
        ErrorCodes.AgentSendFailed,
        HttpStatusCode.BadGateway);
