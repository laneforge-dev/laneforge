using System.Net;

namespace Laneforge.Host.Features.Agents.Exceptions;

internal sealed class AgentArchiveActiveException(Guid agentId)
    : LaneforgeHostException(
        "Agent session is still running",
        $"Agent session '{agentId}' is still running. Stop it before archiving.",
        ErrorCodes.AgentArchiveActive,
        HttpStatusCode.Conflict);
