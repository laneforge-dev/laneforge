using Laneforge.Core.Abstraction.Common;

namespace Laneforge.Core.Git.Exceptions;

internal abstract class RepositoryResolutionException(string message) : Exception(message), ILaneforgeException;
