namespace Laneforge.Common.Runtime;

internal sealed class KeyedLockGate(Action<KeyedLockGate> unused)
{
    private readonly SemaphoreSlim _semaphore = new(1, 1);
    private readonly Action<KeyedLockGate> _unused = unused;
    private int _references;

    public void AddReference() => Interlocked.Increment(ref _references);

    public bool RemoveReference() => Interlocked.Decrement(ref _references) == 0;

    public Task WaitAsync(CancellationToken cancellationToken) => _semaphore.WaitAsync(cancellationToken);

    public bool TryWait() => _semaphore.Wait(0);

    public void Release()
    {
        _semaphore.Release();
        _unused(this);
    }
}
