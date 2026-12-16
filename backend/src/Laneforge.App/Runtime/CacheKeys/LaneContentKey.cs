using Laneforge.App.Workspaces.Lanes.Files;
using Laneforge.Common.Abstraction.Runtime;
using Laneforge.Common.Runtime;

namespace Laneforge.App.Runtime.CacheKeys;

internal readonly record struct LaneContentKey(LaneContentKind Kind, string Commit, string Path) : ICacheKey<LaneFileContent>
{
    private static readonly RuntimeCacheOptions CacheOptions = new("lanes.content") { MaxBytes = 64 * 1024 * 1024 };

    public RuntimeCacheOptions Options => CacheOptions;

    public long SizeOf(LaneFileContent value) => value.SizeInBytes;
}
