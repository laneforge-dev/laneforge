using System.Net;

namespace Laneforge.Host.Features.LaneGit.Exceptions;

internal sealed class LaneMergeInProgressException(string laneName)
    : LaneforgeHostException(
        "Merge in progress",
        $"Lane '{laneName}' has a merge in progress. Finish or abort it first.",
        ErrorCodes.LaneGitMergeInProgress,
        HttpStatusCode.Conflict);
