using Laneforge.Common.Abstraction.Runtime;

namespace Laneforge.App.Sessions.Observed;

[SingletonService]
internal sealed class ObservedLocks(IRuntimeFactory runtime)
{
    public IKeyedLock<SessionImportKey> Import { get; } = runtime.CreateLock<SessionImportKey>();

    public IKeyedLock<string> Source { get; } = runtime.CreateLock<string>(StringComparer.Ordinal);
}
