using Laneforge.Common.Abstraction.Executables;
using Laneforge.Common.Executables;

namespace Laneforge.App.IntegrationTests.Workspaces.Support;

internal sealed class FakeExecutableLocator(IReadOnlyDictionary<string, string> paths) : IExecutableLocator
{
    public Task<ExecutableLookup> FindAsync(ExecutableQuery query, CancellationToken cancellationToken) =>
        Task.FromResult(paths.TryGetValue(query.Name, out var path)
            ? new ExecutableLookup(path, ExecutableSource.Path)
            : new ExecutableLookup(null, ExecutableSource.NotFound));

    public void Invalidate(string name)
    {
    }

    public void InvalidateAll()
    {
    }
}
