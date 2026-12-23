using Laneforge.App.Abstraction.Workspaces;
using Laneforge.App.Workspaces.Radar;
using Laneforge.Testing.Async;

namespace Laneforge.App.IntegrationTests.Workspaces.Support;

internal sealed class BlockingWatchFactory : IRadarLaneWatchFactory
{
    private readonly TaskCompletionSource _started = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource _released = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private int _open;

    public Task Started => _started.Task;

    public bool StartedOnThreadPool { get; private set; }

    public int OpenWatches => Volatile.Read(ref _open);

    public void Release() => _released.TrySetResult();

    public void Close() => Interlocked.Decrement(ref _open);

    public IDisposable Start(WatchedLane lane, Action<WatchedLane, string> changed, Action<WatchedLane> overflowed, Action<WatchedLane> gitChanged)
    {
        StartedOnThreadPool = Thread.CurrentThread.IsThreadPoolThread;
        _started.TrySetResult();
        _released.Task.Wait(TestTimeouts.Long);
        Interlocked.Increment(ref _open);
        return new OpenWatch(this);
    }
}
