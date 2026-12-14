using System.Diagnostics.CodeAnalysis;

namespace Laneforge.Common.Abstraction.Runtime;

public interface IRuntimeCache<TKey, TValue> where TKey : notnull
{
    int Count { get; }
    ValueTask<TValue> GetOrCreateAsync(TKey key, Func<TKey, CancellationToken, Task<TValue>> create, CancellationToken cancellationToken);
    ValueTask<TValue> GetOrCreateAsync<TState>(TKey key, TState state, Func<TKey, TState, CancellationToken, Task<TValue>> create, CancellationToken cancellationToken);
    bool TryGet(TKey key, [MaybeNullWhen(false)] out TValue value);
    void Set(TKey key, TValue value);
    bool Invalidate(TKey key);
    void Clear();
}
