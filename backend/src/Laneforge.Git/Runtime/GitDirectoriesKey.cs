using Laneforge.Common.Paths;

namespace Laneforge.Git.Runtime;

internal readonly record struct GitDirectoriesKey(PathKey Folder) : ICacheKey<GitDirectoryInfo>
{
    public static RuntimeCacheOptions Options { get; } = new("git.directories") { Lifetime = TimeSpan.FromMinutes(10), MaxEntries = 512 };
}
