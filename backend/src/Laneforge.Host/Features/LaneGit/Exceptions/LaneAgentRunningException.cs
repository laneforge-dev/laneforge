using System.Net;

namespace Laneforge.Host.Features.LaneGit.Exceptions;

internal sealed class LaneAgentRunningException(string laneName)
    : LaneforgeHostException(
        "Agent is running",
        $"An agent is working in lane '{laneName}'. Wait until it finishes its turn or stop it.",
        ErrorCodes.LaneGitAgentRunning,
        HttpStatusCode.Conflict);
