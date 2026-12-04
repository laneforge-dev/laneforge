using System.Collections.Concurrent;

namespace Laneforge.Core.Agents.Common;

[SingletonService]
internal sealed class AgentExecutableSettings
{
    private readonly ConcurrentDictionary<string, string> _paths = new(StringComparer.Ordinal);

    public string? GetPath(string executableName) => _paths.GetValueOrDefault(executableName);

    public void SetPath(string executableName, string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            _paths.TryRemove(executableName, out _);
        }
        else
        {
            _paths[executableName] = path;
        }
    }
}
