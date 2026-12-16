using Laneforge.App.Workspaces.Editors;
using Laneforge.Common.Abstraction.Runtime;
using Laneforge.Common.Runtime;

namespace Laneforge.App.Runtime.CacheKeys;

internal readonly record struct EditorsKey() : ICacheKey<IReadOnlyList<DetectedEditor>>
{
    private static readonly RuntimeCacheOptions CacheOptions = new("editors.detected") { Lifetime = TimeSpan.FromMinutes(5) };

    public RuntimeCacheOptions Options => CacheOptions;
}
