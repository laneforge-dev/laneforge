namespace Laneforge.App.Jobs;

[SingletonService]
internal sealed class JobGate
{
    private readonly Lock _lock = new();
    private int _running;
    private TaskCompletionSource _idle = Completed();
    private TaskCompletionSource? _resumed;

    public async Task<IDisposable> EnterAsync(CancellationToken cancellationToken)
    {
        while (true)
        {
            Task paused;
            lock (_lock)
            {
                if (_resumed is null)
                {
                    if (_running++ == 0)
                    {
                        _idle = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
                    }

                    return new Run(this);
                }

                paused = _resumed.Task;
            }

            await paused.WaitAsync(cancellationToken);
        }
    }

    public async Task<IDisposable> PauseAsync(CancellationToken cancellationToken)
    {
        Task idle;
        lock (_lock)
        {
            _resumed ??= new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            idle = _idle.Task;
        }

        await idle.WaitAsync(cancellationToken);
        return new Pause(this);
    }

    private void Exit()
    {
        lock (_lock)
        {
            if (--_running == 0)
            {
                _idle.TrySetResult();
            }
        }
    }

    private void Resume()
    {
        TaskCompletionSource? resumed;
        lock (_lock)
        {
            resumed = _resumed;
            _resumed = null;
        }

        resumed?.TrySetResult();
    }

    private static TaskCompletionSource Completed()
    {
        var source = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        source.SetResult();
        return source;
    }

    private sealed class Run(JobGate gate) : IDisposable
    {
        private int _disposed;

        public void Dispose()
        {
            if (Interlocked.Exchange(ref _disposed, 1) == 0)
            {
                gate.Exit();
            }
        }
    }

    private sealed class Pause(JobGate gate) : IDisposable
    {
        private int _disposed;

        public void Dispose()
        {
            if (Interlocked.Exchange(ref _disposed, 1) == 0)
            {
                gate.Resume();
            }
        }
    }
}
