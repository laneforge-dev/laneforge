using Laneforge.App.Live.Channels;
using Laneforge.App.Live.Handoff;
using Laneforge.Common.Abstraction.Runtime;
using Laneforge.Common.Runtime;

namespace Laneforge.App.Runtime.CacheKeys;

internal readonly record struct TerminalLeaseKey(LiveChannelKey Channel) : ICacheKey<TerminalLease>
{
    private static readonly RuntimeCacheOptions CacheOptions = new("live.terminal-leases") { Lifetime = TimeSpan.FromMinutes(5) };

    public RuntimeCacheOptions Options => CacheOptions;
}
