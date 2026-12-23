using System.Runtime.Versioning;
using Laneforge.Common.Abstraction.Environment;

namespace Laneforge.Common.Executables.Unix;

[SingletonService(typeof(IExecutableSearch))]
[UnsupportedOSPlatform("windows")]
internal sealed class UnixExecutableSearch(UnixLoginShellPath loginShell, IUserEnvironment environment) : IExecutableSearch
{
    public ExecutableLookup FindProcessPath(ExecutableQuery query) =>
        Find(query.Name, environment.Variable("PATH"), ExecutableSource.Path);

    public ExecutableLookup FindKnown(ExecutableQuery query)
    {
        foreach (var file in query.KnownFiles)
        {
            if (File.Exists(file))
            {
                return new ExecutableLookup(Path.GetFullPath(file), ExecutableSource.KnownLocation);
            }
        }

        foreach (var directory in query.KnownDirectories)
        {
            var candidate = Path.Combine(directory, query.Name);
            if (File.Exists(candidate))
            {
                return new ExecutableLookup(Path.GetFullPath(candidate), ExecutableSource.KnownLocation);
            }
        }

        return default;
    }

    public async Task<ExecutableLookup> FindFreshPathAsync(ExecutableQuery query, TimeSpan timeout, CancellationToken cancellationToken) =>
        Find(query.Name, await loginShell.GetAsync(timeout, cancellationToken), ExecutableSource.LoginShellPath);

    private static ExecutableLookup Find(string name, string? path, ExecutableSource source)
    {
        foreach (var directory in (path ?? string.Empty).Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries))
        {
            var candidate = Path.Combine(directory, name);
            if (File.Exists(candidate))
            {
                return new ExecutableLookup(Path.GetFullPath(candidate), source);
            }
        }

        return default;
    }
}
