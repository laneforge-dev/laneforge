namespace Laneforge.Common.Runtime;

internal sealed class PendingWaiter<TResult>
{
    private readonly TaskCompletionSource<PendingWait<TResult>> _completion = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly CancellationTokenSource _lifetime = new();

    public Task<PendingWait<TResult>> Task => _completion.Task;
    public CancellationToken LifetimeToken => _lifetime.Token;

    public bool Complete(PendingWaitOutcome outcome, TResult? result = default)
    {
        if (!_completion.TrySetResult(new PendingWait<TResult>(outcome, result)))
        {
            return false;
        }

        _lifetime.Cancel();
        _lifetime.Dispose();
        return true;
    }
}
