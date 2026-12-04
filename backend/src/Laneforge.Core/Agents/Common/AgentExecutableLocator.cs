using System.Collections.Concurrent;
using Laneforge.Core.Agents.Exceptions;

namespace Laneforge.Core.Agents.Common;

[SingletonService(typeof(IAgentExecutableLocator))]
internal sealed class AgentExecutableLocator(AgentExecutableSettings settings, IExecutableSearch search)
    : IAgentExecutableLocator
{
    private readonly ConcurrentDictionary<string, string> _resolved = new(StringComparer.Ordinal);

    public string Resolve(string executableName, string? configuredPath) =>
        TryResolve(executableName, configuredPath) ?? throw new AgentExecutableNotFoundException(executableName);

    public string? TryResolve(string executableName, string? configuredPath)
    {
        if ((settings.GetPath(executableName) ?? configuredPath) is { Length: > 0 } explicitPath)
        {
            return File.Exists(explicitPath) ? explicitPath : null;
        }

        if (_resolved.TryGetValue(executableName, out var cached))
        {
            return cached;
        }

        return search.Find(executableName) is { } found ? _resolved.GetOrAdd(executableName, found) : null;
    }
}
