using Laneforge.App.Live.Channels;
using Laneforge.App.Runtime.CacheKeys;
using Laneforge.Common.Abstraction.Runtime;

namespace Laneforge.App.Live.Handoff;

[SingletonService]
internal sealed class TerminalLeases(IRuntimeCaches caches)
{
    public static readonly TimeSpan HeartbeatLifetime = TimeSpan.FromSeconds(15);
    public static readonly TimeSpan TakeoverLifetime = TimeSpan.FromMinutes(5);

    public TerminalLease? Find(LiveChannelKey key) => caches.TryGet<TerminalLeaseKey, TerminalLease>(new TerminalLeaseKey(key), out var lease) ? lease : null;

    public TerminalLease Claim(LiveChannelKey key, Guid launchId, int pid, DateTimeOffset now)
    {
        if (Find(key) is { } existing)
        {
            return existing;
        }

        var lease = new TerminalLease { LaunchId = launchId, Pid = pid, LastSeen = now, Ownership = TerminalOwnership.Terminal };
        caches.Set(new TerminalLeaseKey(key), lease);
        return lease;
    }

    public bool RequestTakeover(LiveChannelKey key, DateTimeOffset now)
    {
        if (Find(key) is not { } lease)
        {
            return false;
        }

        if (lease.Ownership != TerminalOwnership.Terminal || now - lease.LastSeen > HeartbeatLifetime)
        {
            return false;
        }

        lease.TakeoverUntil = now + TakeoverLifetime;
        caches.Set(new TerminalLeaseKey(key), lease);
        return true;
    }

    public bool IsReturnedRecently(LiveChannelKey key, DateTimeOffset now) =>
        Find(key) is { } lease && lease.Ownership == TerminalOwnership.Returned && now - lease.LastSeen <= HeartbeatLifetime;

    public void Touch(LiveChannelKey key, TerminalLease lease) => caches.Set(new TerminalLeaseKey(key), lease);

    public void Release(LiveChannelKey key, TerminalOwnership ownership)
    {
        if (Find(key) is { } lease)
        {
            lease.Ownership = ownership;
            caches.Set(new TerminalLeaseKey(key), lease);
        }
    }
}
