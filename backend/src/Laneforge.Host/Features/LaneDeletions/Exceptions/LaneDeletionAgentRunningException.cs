using System.Net;

namespace Laneforge.Host.Features.LaneDeletions.Exceptions;

internal sealed class LaneDeletionAgentRunningException(string laneId)
    : LaneforgeHostException(
        "Agent still running",
        $"An agent is still running in lane '{laneId}'. Delete it when the agent finishes, or stop the agent first.",
        ErrorCodes.LaneDeletionAgentRunning,
        HttpStatusCode.Conflict);
