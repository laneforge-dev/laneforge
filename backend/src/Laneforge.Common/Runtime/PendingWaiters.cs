using Laneforge.Common.Abstraction.Runtime;

namespace Laneforge.Common.Runtime;

internal sealed class PendingWaiters<TKey, TResult> : IPendingWaiters<TKey, TResult> where TKey : notnull
{
    private readonly object _gate = new();
    private readonly Dictionary<TKey, PendingWaiter<TResult>> _waiters;
    private readonly TimeProvider _time;

    public PendingWaiters(IEqualityComparer<TKey>? comparer, TimeProvider time)
    {
        _waiters = new(comparer ?? EqualityComparer<TKey>.Default);
        _time = time;
    }

    public Task<PendingWait<TResult>> WaitAsync(TKey key, TimeSpan timeout, CancellationToken cancellationToken)
    {
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(timeout, TimeSpan.Zero);
        var waiter = new PendingWaiter<TResult>();
        PendingWaiter<TResult>? previous;
        lock (_gate)
        {
            _waiters.Remove(key, out previous);
            _waiters.Add(key, waiter);
        }

        previous?.Complete(PendingWaitOutcome.Superseded);
        _ = CompleteLaterAsync(key, waiter, timeout, cancellationToken);
        return waiter.Task;
    }

    public bool TryResolve(TKey key, TResult result) =>
        Take(key)?.Complete(PendingWaitOutcome.Resolved, result) == true;

    public bool TryCancel(TKey key) =>
        Take(key)?.Complete(PendingWaitOutcome.Cancelled) == true;

    public bool IsWaiting(TKey key)
    {
        lock (_gate)
        {
            return _waiters.ContainsKey(key);
        }
    }

    public void CancelAll()
    {
        PendingWaiter<TResult>[] waiters;
        lock (_gate)
        {
            waiters = [.. _waiters.Values];
            _waiters.Clear();
        }

        foreach (var waiter in waiters)
        {
            waiter.Complete(PendingWaitOutcome.Cancelled);
        }
    }

    private PendingWaiter<TResult>? Take(TKey key)
    {
        lock (_gate)
        {
            return _waiters.Remove(key, out var waiter) ? waiter : null;
        }
    }

    private async Task CompleteLaterAsync(TKey key, PendingWaiter<TResult> waiter, TimeSpan timeout, CancellationToken cancellationToken)
    {
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, waiter.LifetimeToken);
        try
        {
            await Task.Delay(timeout, _time, linked.Token);
            RemoveAndComplete(key, waiter, PendingWaitOutcome.TimedOut);
        }
        catch (OperationCanceledException)
        {
            if (cancellationToken.IsCancellationRequested)
            {
                RemoveAndComplete(key, waiter, PendingWaitOutcome.Cancelled);
            }
        }
    }

    private void RemoveAndComplete(TKey key, PendingWaiter<TResult> waiter, PendingWaitOutcome outcome)
    {
        lock (_gate)
        {
            if (!_waiters.TryGetValue(key, out var current) || !ReferenceEquals(current, waiter))
            {
                return;
            }

            _waiters.Remove(key);
        }

        waiter.Complete(outcome);
    }
}
