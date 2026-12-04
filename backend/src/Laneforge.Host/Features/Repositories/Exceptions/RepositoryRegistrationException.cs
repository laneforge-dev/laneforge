using System.Net;

namespace Laneforge.Host.Features.Repositories.Exceptions;

internal sealed class RepositoryRegistrationException(string message, string errorCode)
    : LaneforgeException("The repository cannot be registered", message, errorCode, HttpStatusCode.BadRequest);
