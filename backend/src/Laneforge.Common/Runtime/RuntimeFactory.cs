using Laneforge.Common.Abstraction.Runtime;

namespace Laneforge.Common.Runtime;

[SingletonService(typeof(IRuntimeFactory))]
internal sealed class RuntimeFactory(TimeProvider time) : IRuntimeFactory
{
    public IKeyedLock<TKey> CreateLock<TKey>(IEqualityComparer<TKey>? comparer = null) where TKey : notnull =>
        new KeyedLock<TKey>(comparer);

    public IRuntimeCache<TKey, TValue> CreateCache<TKey, TValue>(RuntimeCacheOptions options, IEqualityComparer<TKey>? comparer = null, Func<TValue, long>? sizeOf = null) where TKey : notnull =>
        new RuntimeCache<TKey, TValue>(options, comparer, sizeOf, time);

    public IPendingWaiters<TKey, TResult> CreateWaiters<TKey, TResult>(IEqualityComparer<TKey>? comparer = null) where TKey : notnull =>
        new PendingWaiters<TKey, TResult>(comparer, time);
}
