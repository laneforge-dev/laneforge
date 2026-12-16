using Laneforge.App.Workspaces.Lanes.Files;
using Laneforge.Common.Abstraction.Runtime;
using Laneforge.Common.Runtime;

namespace Laneforge.App.Runtime.CacheKeys;

internal readonly record struct LaneContentKey(LaneContentKind Kind, string Commit, string Path) : ICacheKey<LaneFileContent>
{
    public static RuntimeCacheOptions Options { get; } = new("lanes.content") { MaxBytes = 64 * 1024 * 1024 };

    public static long SizeOf(LaneFileContent value) => value.SizeInBytes;
}
