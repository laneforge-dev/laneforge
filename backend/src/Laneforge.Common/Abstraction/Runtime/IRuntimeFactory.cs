using Laneforge.Common.Runtime;

namespace Laneforge.Common.Abstraction.Runtime;

public interface IRuntimeFactory
{
    IKeyedLock<TKey> CreateLock<TKey>(IEqualityComparer<TKey>? comparer = null) where TKey : notnull;
    IRuntimeCache<TKey, TValue> CreateCache<TKey, TValue>(RuntimeCacheOptions options, IEqualityComparer<TKey>? comparer = null, Func<TValue, long>? sizeOf = null) where TKey : notnull;
    IPendingWaiters<TKey, TResult> CreateWaiters<TKey, TResult>(IEqualityComparer<TKey>? comparer = null) where TKey : notnull;
}
