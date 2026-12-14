using Laneforge.Common.Abstraction.Runtime;

namespace Laneforge.App.Sessions.Runtime;

[SingletonService]
internal sealed class SessionLocks(IRuntimeFactory runtime)
{
    public IKeyedLock<Guid> Lifecycle { get; } = runtime.CreateLock<Guid>();
    public IKeyedLock<Guid> Write { get; } = runtime.CreateLock<Guid>();
    public IKeyedLock<Guid> Lane { get; } = runtime.CreateLock<Guid>();
}
