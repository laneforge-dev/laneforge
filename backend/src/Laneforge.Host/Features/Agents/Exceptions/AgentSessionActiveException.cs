using System.Net;

namespace Laneforge.Host.Features.Agents.Exceptions;

internal sealed class AgentSessionActiveException(Guid agentId)
    : LaneforgeHostException(
        "Agent session is still active",
        $"The log of agent session '{agentId}' changed recently. Close its terminal first, then confirm.",
        ErrorCodes.AgentSessionActive,
        HttpStatusCode.Conflict);
