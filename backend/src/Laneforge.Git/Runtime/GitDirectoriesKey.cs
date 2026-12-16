using Laneforge.Common.Paths;

namespace Laneforge.Git.Runtime;

internal readonly record struct GitDirectoriesKey(PathKey Folder) : ICacheKey<GitDirectoryInfo>
{
    private static readonly RuntimeCacheOptions CacheOptions = new("git.directories") { Lifetime = TimeSpan.FromMinutes(10), MaxEntries = 512 };

    public RuntimeCacheOptions Options => CacheOptions;
}
