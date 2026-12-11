using System.Net;

namespace Laneforge.Host.Features.LaneDeletions.Exceptions;

internal sealed class LaneDeletionMainWorktreeException()
    : LaneforgeHostException(
        "Main checkout cannot be removed",
        "The main lane only deletes its imported chat. The repository's main checkout and base branch stay.",
        ErrorCodes.LaneDeletionMainWorktree,
        HttpStatusCode.BadRequest);
