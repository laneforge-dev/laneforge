using Laneforge.Common.Runtime;

namespace Laneforge.Common.Abstraction.Runtime;

public interface IPendingWaiters<TKey, TResult> where TKey : notnull
{
    Task<PendingWait<TResult>> WaitAsync(TKey key, TimeSpan timeout, CancellationToken cancellationToken);
    bool TryResolve(TKey key, TResult result);
    bool TryCancel(TKey key);
    bool IsWaiting(TKey key);
    void CancelAll();
}
