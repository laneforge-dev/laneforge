using Laneforge.Common.Abstraction.Runtime;
using Laneforge.Common.Runtime;

namespace Laneforge.App.Runtime.CacheKeys;

internal readonly record struct MergeBaseKey(string HeadCommit, string BaseCommit) : ICacheKey<string>
{
    private static readonly RuntimeCacheOptions CacheOptions = new("radar.merge-bases") { MaxEntries = 4096 };

    public RuntimeCacheOptions Options => CacheOptions;
}
