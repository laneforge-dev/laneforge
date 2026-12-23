namespace Laneforge.App.UnitTests.Jobs;

internal sealed class JobRunLog
{
    private readonly List<object> _services = [];
    private int _failuresLeft;

    public int Runs
    {
        get
        {
            lock (_services)
            {
                return _services.Count;
            }
        }
    }

    public IReadOnlyList<object> Services
    {
        get
        {
            lock (_services)
            {
                return [.. _services];
            }
        }
    }

    public void FailNext(int count) => _failuresLeft = count;

    public Task RunAsync(object service)
    {
        lock (_services)
        {
            _services.Add(service);
        }

        if (Interlocked.Decrement(ref _failuresLeft) >= 0)
        {
            throw new InvalidOperationException("Job failed.");
        }

        return Task.CompletedTask;
    }
}
