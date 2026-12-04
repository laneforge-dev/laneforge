using System.Net;

namespace Laneforge.Host.Features.Agents.Exceptions;

internal sealed class AgentAlreadyManagedException(Guid agentId)
    : LaneforgeException(
        "Agent is already managed",
        $"Agent session '{agentId}' is already controlled by Laneforge.",
        ErrorCodes.AgentAlreadyManaged,
        HttpStatusCode.Conflict);
