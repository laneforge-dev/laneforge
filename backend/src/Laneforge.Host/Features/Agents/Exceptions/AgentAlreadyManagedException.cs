using System.Net;

namespace Laneforge.Host.Features.Agents.Exceptions;

internal sealed class AgentAlreadyManagedException(Guid agentId)
    : LaneforgeHostException(
        "Agent is already managed",
        $"Agent session '{agentId}' is already controlled by Laneforge.",
        ErrorCodes.AgentAlreadyManaged,
        HttpStatusCode.Conflict);
