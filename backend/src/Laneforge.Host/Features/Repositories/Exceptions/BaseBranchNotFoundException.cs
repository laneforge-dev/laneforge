using System.Net;

namespace Laneforge.Host.Features.Repositories.Exceptions;

internal sealed class BaseBranchNotFoundException(string baseBranch)
    : LaneforgeException(
        "Base branch not found",
        $"The branch '{baseBranch}' does not exist.",
        ErrorCodes.RepositoryBaseBranchNotFound,
        HttpStatusCode.BadRequest);
