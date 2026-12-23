using Laneforge.Common.Executables;

namespace Laneforge.Common.Abstraction.Executables;

public interface IExecutableLocator
{
    Task<ExecutableLookup> FindAsync(ExecutableQuery query, CancellationToken cancellationToken);
    void Invalidate(string name);
    void InvalidateAll();
}
