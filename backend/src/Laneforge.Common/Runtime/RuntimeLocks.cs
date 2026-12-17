using System.Collections.Concurrent;
using Laneforge.Common.Abstraction.Runtime;

namespace Laneforge.Common.Runtime;

[SingletonService(typeof(IRuntimeLocks))]
internal sealed class RuntimeLocks : IRuntimeLocks
{
    private readonly ConcurrentDictionary<Type, object> _locks = new();

    public ValueTask<KeyedLockLease> AcquireAsync<TKey>(TKey key, CancellationToken cancellationToken) where TKey : struct, ILockKey =>
        LockFor<TKey>().AcquireAsync(key, cancellationToken);

    public bool TryAcquire<TKey>(TKey key, out KeyedLockLease lease) where TKey : struct, ILockKey =>
        LockFor<TKey>().TryAcquire(key, out lease);

    private KeyedLock<TKey> LockFor<TKey>() where TKey : struct, ILockKey =>
        (KeyedLock<TKey>)_locks.GetOrAdd(typeof(TKey), static _ => new KeyedLock<TKey>());
}
