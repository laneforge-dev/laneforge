using Laneforge.Common.Paths;

namespace Laneforge.Git.Runtime;

internal readonly record struct GitRepositoryLock(PathKey CommonDirectory) : ILockKey;
