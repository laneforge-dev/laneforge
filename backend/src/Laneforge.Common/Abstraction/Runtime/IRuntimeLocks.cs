using Laneforge.Common.Runtime;

namespace Laneforge.Common.Abstraction.Runtime;

public interface IRuntimeLocks
{
    ValueTask<KeyedLockLease> AcquireAsync<TKey>(TKey key, CancellationToken cancellationToken) where TKey : struct, ILockKey;
    bool TryAcquire<TKey>(TKey key, out KeyedLockLease lease) where TKey : struct, ILockKey;
}
