namespace Laneforge.Common.Runtime;

public readonly struct KeyedLockLease : IDisposable
{
    private readonly KeyedLockLeaseState? _state;

    internal KeyedLockLease(KeyedLockLeaseState state) => _state = state;

    public bool IsHeld => _state is not null;

    public void Dispose() => _state?.Release();
}
