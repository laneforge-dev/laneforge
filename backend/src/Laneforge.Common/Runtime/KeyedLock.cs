using Laneforge.Common.Abstraction.Runtime;

namespace Laneforge.Common.Runtime;

internal sealed class KeyedLock<TKey> : IKeyedLock<TKey> where TKey : notnull
{
    private readonly object _sync = new();
    private readonly Dictionary<TKey, KeyedLockGate> _gates;

    public KeyedLock(IEqualityComparer<TKey>? comparer) => _gates = new(comparer ?? EqualityComparer<TKey>.Default);

    public async ValueTask<KeyedLockLease> AcquireAsync(TKey key, CancellationToken cancellationToken)
    {
        var gate = GetGate(key);
        try
        {
            await gate.WaitAsync(cancellationToken);
            return new KeyedLockLease(new KeyedLockLeaseState(gate));
        }
        catch
        {
            RemoveReference(key, gate);
            throw;
        }
    }

    public bool TryAcquire(TKey key, out KeyedLockLease lease)
    {
        var gate = GetGate(key);
        if (gate.TryWait())
        {
            lease = new KeyedLockLease(new KeyedLockLeaseState(gate));
            return true;
        }

        RemoveReference(key, gate);
        lease = default;
        return false;
    }

    private KeyedLockGate GetGate(TKey key)
    {
        lock (_sync)
        {
            if (!_gates.TryGetValue(key, out var gate))
            {
                gate = new KeyedLockGate(released => RemoveReference(key, released));
                _gates.Add(key, gate);
            }

            gate.AddReference();
            return gate;
        }
    }

    private void RemoveReference(TKey key, KeyedLockGate gate)
    {
        lock (_sync)
        {
            if (gate.RemoveReference()
                && _gates.TryGetValue(key, out var current)
                && ReferenceEquals(current, gate))
            {
                _gates.Remove(key);
            }
        }
    }
}
