using Laneforge.Common.Abstraction.Runtime;
using Laneforge.Common.Runtime;

namespace Laneforge.App.Runtime.CacheKeys;

internal readonly record struct MergeBaseKey(string HeadCommit, string BaseCommit) : ICacheKey<string>
{
    public static RuntimeCacheOptions Options { get; } = new("radar.merge-bases") { MaxEntries = 4096 };
}
