using Laneforge.Common.Abstraction.Paths;
using Laneforge.Common.Abstraction.Runtime;

namespace Laneforge.App.Workspaces.Repositories;

[SingletonService]
internal sealed class RepositoryLocks(IRuntimeFactory runtime, IPathRules paths)
{
    public IKeyedLock<Guid> Write { get; } = runtime.CreateLock<Guid>();

    public IKeyedLock<string> Register { get; } = runtime.CreateLock<string>(paths.PathComparer);
}
