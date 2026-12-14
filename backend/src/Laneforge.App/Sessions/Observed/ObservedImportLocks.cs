using Laneforge.Common.Abstraction.Runtime;

namespace Laneforge.App.Sessions.Observed;

[SingletonService]
internal sealed class ObservedImportLocks(IRuntimeFactory runtime)
{
    public IKeyedLock<SessionImportKey> Lock { get; } = runtime.CreateLock<SessionImportKey>();
}
