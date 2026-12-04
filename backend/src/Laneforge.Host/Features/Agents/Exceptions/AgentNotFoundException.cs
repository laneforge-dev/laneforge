using System.Net;

namespace Laneforge.Host.Features.Agents.Exceptions;

internal sealed class AgentNotFoundException(Guid agentId)
    : LaneforgeHostException("Agent not found", $"No agent session with ID '{agentId}' exists.", ErrorCodes.AgentNotFound, HttpStatusCode.NotFound);
