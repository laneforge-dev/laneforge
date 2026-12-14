using System.Runtime.Versioning;

namespace Laneforge.Common.Executables.Windows;

[SingletonService(typeof(IExecutableSearch))]
[SupportedOSPlatform("windows")]
internal sealed class WindowsExecutableSearch : IExecutableSearch
{
    private const string DefaultExtensions = ".COM;.EXE;.BAT;.CMD";
    private static readonly string[] LaunchableExtensions = [".EXE", ".COM", ".CMD", ".BAT"];

    public ExecutableLookup FindProcessPath(ExecutableQuery query) =>
        Find(query.Name, Environment.GetEnvironmentVariable("PATH"), ExecutableSource.Path);

    public ExecutableLookup FindKnown(ExecutableQuery query)
    {
        foreach (var file in query.KnownFiles)
        {
            if (File.Exists(file))
            {
                return new ExecutableLookup(Path.GetFullPath(file), ExecutableSource.KnownLocation);
            }
        }

        foreach (var extension in Extensions(query.Name))
        {
            foreach (var directory in query.KnownDirectories)
            {
                var candidate = Path.Combine(directory, query.Name + extension);
                if (File.Exists(candidate))
                {
                    return new ExecutableLookup(Path.GetFullPath(candidate), ExecutableSource.KnownLocation);
                }
            }
        }

        return default;
    }

    public Task<ExecutableLookup> FindFreshPathAsync(ExecutableQuery query, TimeSpan timeout, CancellationToken cancellationToken) =>
        Task.FromResult(Find(query.Name, WindowsEnvironmentPath.Read(), ExecutableSource.RegistryPath));

    private static ExecutableLookup Find(string name, string? path, ExecutableSource source)
    {
        foreach (var extension in Extensions(name))
        {
            foreach (var directory in (path ?? string.Empty).Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                var candidate = Path.Combine(directory.Trim('"'), name + extension);
                if (File.Exists(candidate))
                {
                    return new ExecutableLookup(Path.GetFullPath(candidate), source);
                }
            }
        }

        return default;
    }

    private static IEnumerable<string> Extensions(string name)
    {
        if (LaunchableExtensions.Contains(Path.GetExtension(name), StringComparer.OrdinalIgnoreCase))
        {
            return [string.Empty];
        }

        return (Environment.GetEnvironmentVariable("PATHEXT") is { Length: > 0 } value ? value : DefaultExtensions)
            .Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(extension => LaunchableExtensions.Contains(extension, StringComparer.OrdinalIgnoreCase))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(extension => string.Equals(extension, ".EXE", StringComparison.OrdinalIgnoreCase) ? 0 : 1)
            .Select(extension => extension.ToLowerInvariant());
    }
}
