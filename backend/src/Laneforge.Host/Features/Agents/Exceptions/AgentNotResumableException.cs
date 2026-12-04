using System.Net;

namespace Laneforge.Host.Features.Agents.Exceptions;

internal sealed class AgentNotResumableException(Guid agentId)
    : LaneforgeHostException(
        "Agent cannot be resumed",
        $"Agent session '{agentId}' is not running and has no vendor session to resume.",
        ErrorCodes.AgentNotResumable,
        HttpStatusCode.Conflict);
