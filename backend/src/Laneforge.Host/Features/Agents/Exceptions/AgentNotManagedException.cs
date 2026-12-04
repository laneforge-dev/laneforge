using System.Net;

namespace Laneforge.Host.Features.Agents.Exceptions;

internal sealed class AgentNotManagedException(Guid agentId)
    : LaneforgeHostException(
        "Agent is view only",
        $"Agent session '{agentId}' was not started by Laneforge and cannot be controlled.",
        ErrorCodes.AgentNotManaged,
        HttpStatusCode.Conflict);
