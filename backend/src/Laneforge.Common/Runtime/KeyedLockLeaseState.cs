namespace Laneforge.Common.Runtime;

internal sealed class KeyedLockLeaseState(KeyedLockGate gate)
{
    private int _released;

    public void Release()
    {
        if (Interlocked.Exchange(ref _released, 1) == 0)
        {
            gate.Release();
        }
    }
}
