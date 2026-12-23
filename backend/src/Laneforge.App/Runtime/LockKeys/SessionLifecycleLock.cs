using Laneforge.Common.Abstraction.Runtime;

namespace Laneforge.App.Runtime.LockKeys;

internal readonly record struct SessionLifecycleLock(Guid SessionId) : ILockKey;
