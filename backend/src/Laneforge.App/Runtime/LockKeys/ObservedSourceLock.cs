using Laneforge.Common.Abstraction.Runtime;

namespace Laneforge.App.Runtime.LockKeys;

internal readonly record struct ObservedSourceLock(string SourceKey) : ILockKey;
