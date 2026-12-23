using System.Collections.Concurrent;
using Laneforge.Common.Abstraction.Runtime;
using Laneforge.Common.Abstraction.Testing;
using Laneforge.Common.Runtime;

namespace Laneforge.App.Live.Channels;

[SingletonService]
internal sealed class LiveChannels(IRuntimeFactory runtime) : IResettableState
{
    private readonly ConcurrentDictionary<LiveChannelKey, byte> _connected = new();
    private readonly IPendingWaiters<LiveChannelKey, bool> _waiters = runtime.CreateWaiters<LiveChannelKey, bool>();

    public bool IsConnected(LiveChannelKey key) => _connected.ContainsKey(key);

    public ValueTask ResetAsync(CancellationToken cancellationToken)
    {
        _waiters.CancelAll();
        _connected.Clear();
        return ValueTask.CompletedTask;
    }

    public bool Connect(LiveChannelKey key) => _connected.TryAdd(key, 0);

    public void Disconnect(LiveChannelKey key)
    {
        _connected.TryRemove(key, out _);
        _waiters.TryCancel(key);
    }

    public void Notify(LiveChannelKey key) => _waiters.TryResolve(key, true);

    public Task<PendingWait<bool>> WaitAsync(LiveChannelKey key, TimeSpan timeout, CancellationToken cancellationToken) => _waiters.WaitAsync(key, timeout, cancellationToken);
}
