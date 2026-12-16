namespace Laneforge.Common.Abstraction.Runtime;

public interface IRuntimeFactory
{
    IPendingWaiters<TKey, TResult> CreateWaiters<TKey, TResult>(IEqualityComparer<TKey>? comparer = null) where TKey : notnull;
}
