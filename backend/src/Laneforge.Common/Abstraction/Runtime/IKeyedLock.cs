using Laneforge.Common.Runtime;

namespace Laneforge.Common.Abstraction.Runtime;

public interface IKeyedLock<TKey> where TKey : notnull
{
    ValueTask<KeyedLockLease> AcquireAsync(TKey key, CancellationToken cancellationToken);
    bool TryAcquire(TKey key, out KeyedLockLease lease);
}
