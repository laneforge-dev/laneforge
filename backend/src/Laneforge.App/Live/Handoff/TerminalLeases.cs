using Laneforge.App.Live.Channels;
using Laneforge.Common.Abstraction.Runtime;
using Laneforge.Common.Runtime;

namespace Laneforge.App.Live.Handoff;

[SingletonService]
internal sealed class TerminalLeases(IRuntimeFactory runtime)
{
    public static readonly TimeSpan HeartbeatLifetime = TimeSpan.FromSeconds(15);
    public static readonly TimeSpan TakeoverLifetime = TimeSpan.FromMinutes(5);

    private readonly IRuntimeCache<LiveChannelKey, TerminalLease> _leases =
        runtime.CreateCache<LiveChannelKey, TerminalLease>(new RuntimeCacheOptions("terminal-leases") { Lifetime = TimeSpan.FromMinutes(5) });

    public IKeyedLock<LiveChannelKey> Gate { get; } = runtime.CreateLock<LiveChannelKey>();

    public TerminalLease? Find(LiveChannelKey key) => _leases.TryGet(key, out var lease) ? lease : null;

    public TerminalLease Claim(LiveChannelKey key, Guid launchId, int pid, DateTimeOffset now)
    {
        if (_leases.TryGet(key, out var existing))
        {
            return existing;
        }

        var lease = new TerminalLease { LaunchId = launchId, Pid = pid, LastSeen = now, Ownership = TerminalOwnership.Terminal };
        _leases.Set(key, lease);
        return lease;
    }

    public bool RequestTakeover(LiveChannelKey key, DateTimeOffset now)
    {
        if (!_leases.TryGet(key, out var lease))
        {
            return false;
        }

        if (lease.Ownership != TerminalOwnership.Terminal || now - lease.LastSeen > HeartbeatLifetime)
        {
            return false;
        }

        lease.TakeoverUntil = now + TakeoverLifetime;
        _leases.Set(key, lease);
        return true;
    }

    public bool IsReturnedRecently(LiveChannelKey key, DateTimeOffset now) =>
        _leases.TryGet(key, out var lease) && lease.Ownership == TerminalOwnership.Returned && now - lease.LastSeen <= HeartbeatLifetime;

    public void Touch(LiveChannelKey key, TerminalLease lease) => _leases.Set(key, lease);

    public void Release(LiveChannelKey key, TerminalOwnership ownership)
    {
        if (_leases.TryGet(key, out var lease))
        {
            lease.Ownership = ownership;
            _leases.Set(key, lease);
        }
    }
}
