using Laneforge.App.Sessions.Observed;
using Laneforge.Common.Abstraction.Runtime;

namespace Laneforge.App.Runtime.LockKeys;

internal readonly record struct SessionImportLock(SessionImportKey Session) : ILockKey;
