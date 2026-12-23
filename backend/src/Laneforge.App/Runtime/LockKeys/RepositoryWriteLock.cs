using Laneforge.Common.Abstraction.Runtime;

namespace Laneforge.App.Runtime.LockKeys;

internal readonly record struct RepositoryWriteLock(Guid RepositoryId) : ILockKey;
