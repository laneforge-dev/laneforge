using System.Collections.Concurrent;
using Laneforge.Common.Abstraction.Executables;
using Laneforge.Common.Abstraction.Testing;
using Microsoft.Extensions.Options;

namespace Laneforge.Common.Executables;

[SingletonService(typeof(IExecutableLocator))]
internal sealed class ExecutableLocator(
    IExecutableSearch search,
    IOptions<ExecutableOptions> options,
    TimeProvider time) : IExecutableLocator, IResettableState
{
    private readonly ConcurrentDictionary<ExecutableCacheKey, ExecutableCacheEntry> _cache = new();

    public ValueTask ResetAsync(CancellationToken cancellationToken)
    {
        _cache.Clear();
        return ValueTask.CompletedTask;
    }

    public async Task<ExecutableLookup> FindAsync(ExecutableQuery query, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(query.Name);
        var key = new ExecutableCacheKey(query.Name, query.ConfiguredPath);
        var now = time.GetUtcNow();
        if (_cache.TryGetValue(key, out var cached) && cached.Expires > now)
        {
            return cached.Lookup;
        }

        var lookup = FindConfigured(query)
                     ?? Found(search.FindProcessPath(query))
                     ?? Found(search.FindKnown(query))
                     ?? Found(await search.FindFreshPathAsync(query, options.Value.LoginShellTimeout, cancellationToken))
                     ?? new ExecutableLookup(null, ExecutableSource.NotFound);
        var lifetime = lookup.Found ? options.Value.HitLifetime : options.Value.MissLifetime;
        _cache[key] = new ExecutableCacheEntry(lookup, now + lifetime);
        return lookup;
    }

    public void Invalidate(string name)
    {
        foreach (var key in _cache.Keys.Where(key => string.Equals(key.Name, name, StringComparison.Ordinal)))
        {
            _cache.TryRemove(key, out _);
        }
    }

    public void InvalidateAll() => _cache.Clear();

    private static ExecutableLookup? FindConfigured(ExecutableQuery query)
    {
        if (query.ConfiguredPath is not { Length: > 0 } configured)
        {
            return null;
        }

        return File.Exists(configured)
            ? new ExecutableLookup(Path.GetFullPath(configured), ExecutableSource.Configured)
            : new ExecutableLookup(null, ExecutableSource.ConfiguredMissing);
    }

    private static ExecutableLookup? Found(ExecutableLookup lookup) => lookup.Found ? lookup : null;
}
