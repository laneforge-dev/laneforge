using Laneforge.Common.Abstraction.Runtime;

namespace Laneforge.Common.Runtime;

[SingletonService(typeof(IRuntimeFactory))]
internal sealed class RuntimeFactory(TimeProvider time) : IRuntimeFactory
{
    public IPendingWaiters<TKey, TResult> CreateWaiters<TKey, TResult>(IEqualityComparer<TKey>? comparer = null) where TKey : notnull =>
        new PendingWaiters<TKey, TResult>(comparer, time);
}
