using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using Laneforge.Common.Abstraction.Runtime;
using Laneforge.Common.Abstraction.Testing;

namespace Laneforge.Common.Runtime;

[SingletonService(typeof(IRuntimeCaches))]
internal sealed class RuntimeCaches(TimeProvider time) : IRuntimeCaches, IResettableState
{
    private readonly ConcurrentDictionary<Type, object> _caches = new();

    public ValueTask<TValue> GetOrCreateAsync<TKey, TValue>(TKey key, Func<TKey, CancellationToken, Task<TValue>> create, CancellationToken cancellationToken)
        where TKey : struct, ICacheKey<TValue> =>
        CacheFor<TKey, TValue>(key).GetOrCreateAsync(key, create, cancellationToken);

    public ValueTask<TValue> GetOrCreateAsync<TKey, TState, TValue>(TKey key, TState state, Func<TKey, TState, CancellationToken, Task<TValue>> create, CancellationToken cancellationToken)
        where TKey : struct, ICacheKey<TValue> =>
        CacheFor<TKey, TValue>(key).GetOrCreateAsync(key, state, create, cancellationToken);

    public bool TryGet<TKey, TValue>(TKey key, [MaybeNullWhen(false)] out TValue value) where TKey : struct, ICacheKey<TValue> =>
        CacheFor<TKey, TValue>(key).TryGet(key, out value);

    public void Set<TKey, TValue>(TKey key, TValue value) where TKey : struct, ICacheKey<TValue> =>
        CacheFor<TKey, TValue>(key).Set(key, value);

    public bool Invalidate<TKey>(TKey key) where TKey : struct, ICacheKey =>
        EntriesFor<TKey>()?.Invalidate(key) ?? false;

    public void Clear<TKey>() where TKey : struct, ICacheKey => EntriesFor<TKey>()?.Clear();

    public ValueTask ResetAsync(CancellationToken cancellationToken)
    {
        _caches.Clear();
        return ValueTask.CompletedTask;
    }

    private IRuntimeCacheEntries<TKey>? EntriesFor<TKey>() where TKey : struct, ICacheKey =>
        _caches.TryGetValue(typeof(TKey), out var cache) ? (IRuntimeCacheEntries<TKey>)cache : null;

    private RuntimeCache<TKey, TValue> CacheFor<TKey, TValue>(TKey key) where TKey : struct, ICacheKey<TValue> =>
        _caches.TryGetValue(typeof(TKey), out var cache)
            ? (RuntimeCache<TKey, TValue>)cache
            : (RuntimeCache<TKey, TValue>)_caches.GetOrAdd(typeof(TKey), new RuntimeCache<TKey, TValue>(key.Options, key.SizeOf, time));
}
