using Laneforge.Common.Abstraction.Runtime;

namespace Laneforge.App.Runtime.LockKeys;

internal readonly record struct RadarRefreshLock(Guid RepositoryId) : ILockKey;
