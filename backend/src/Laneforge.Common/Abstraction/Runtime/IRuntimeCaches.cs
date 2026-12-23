using System.Diagnostics.CodeAnalysis;

namespace Laneforge.Common.Abstraction.Runtime;

public interface IRuntimeCaches
{
    ValueTask<TValue> GetOrCreateAsync<TKey, TValue>(TKey key, Func<TKey, CancellationToken, Task<TValue>> create, CancellationToken cancellationToken)
        where TKey : struct, ICacheKey<TValue>;
    ValueTask<TValue> GetOrCreateAsync<TKey, TState, TValue>(TKey key, TState state, Func<TKey, TState, CancellationToken, Task<TValue>> create, CancellationToken cancellationToken)
        where TKey : struct, ICacheKey<TValue>;
    bool TryGet<TKey, TValue>(TKey key, [MaybeNullWhen(false)] out TValue value) where TKey : struct, ICacheKey<TValue>;
    void Set<TKey, TValue>(TKey key, TValue value) where TKey : struct, ICacheKey<TValue>;
    bool Invalidate<TKey>(TKey key) where TKey : struct, ICacheKey;
    void Clear<TKey>() where TKey : struct, ICacheKey;
}
