using Laneforge.Common.Abstraction.Runtime;
using Laneforge.Common.Paths;

namespace Laneforge.App.Runtime.LockKeys;

internal readonly record struct RepositoryRegistrationLock(PathKey Path) : ILockKey;
