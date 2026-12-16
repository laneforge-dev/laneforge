using Laneforge.App.Sessions.Observed;
using Laneforge.Common.Abstraction.Runtime;
using Laneforge.Common.Paths;
using Laneforge.Common.Runtime;

namespace Laneforge.App.Runtime.CacheKeys;

internal readonly record struct ObservedLaneKey(PathKey Folder) : ICacheKey<ObservedLaneMatch>
{
    public static RuntimeCacheOptions Options { get; } = new("observed.lanes") { Lifetime = TimeSpan.FromSeconds(30) };
}
