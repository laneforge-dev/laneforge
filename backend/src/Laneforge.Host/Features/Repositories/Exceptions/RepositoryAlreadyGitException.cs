using System.Net;

namespace Laneforge.Host.Features.Repositories.Exceptions;

internal sealed class RepositoryAlreadyGitException(string path)
    : LaneforgeHostException(
        "Already a Git repository",
        $"'{path}' is already inside a Git repository. Add it as a repository instead.",
        ErrorCodes.RepositoryAlreadyGit,
        HttpStatusCode.Conflict);
