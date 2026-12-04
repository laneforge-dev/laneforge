using System.Net;

namespace Laneforge.Host.Features.Repositories.Exceptions;

internal sealed class RepositoryNotFoundException(Guid repositoryId)
    : LaneforgeHostException(
        "Repository not found",
        $"No repository with ID '{repositoryId}' is registered.",
        ErrorCodes.RepositoryNotFound,
        HttpStatusCode.NotFound);
