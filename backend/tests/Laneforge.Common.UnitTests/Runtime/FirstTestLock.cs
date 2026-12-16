using Laneforge.Common.Abstraction.Runtime;

namespace Laneforge.Common.UnitTests.Runtime;

internal readonly record struct FirstTestLock(Guid Id) : ILockKey;
