using System.Net;

namespace Laneforge.Host.Features.Repositories.Exceptions;

internal sealed class RepositoryInitializeFailedException(string path, string output)
    : LaneforgeHostException(
        "Git could not be initialized",
        string.IsNullOrWhiteSpace(output)
            ? $"Git could not initialize '{path}'."
            : $"Git could not initialize '{path}': {output}",
        ErrorCodes.RepositoryInitializeFailed,
        HttpStatusCode.BadRequest);
