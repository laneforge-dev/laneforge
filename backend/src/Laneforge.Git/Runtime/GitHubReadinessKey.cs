namespace Laneforge.Git.Runtime;

internal readonly record struct GitHubReadinessKey(string ExecutablePath) : ICacheKey<GitHubInstallation>
{
    private static readonly RuntimeCacheOptions CacheOptions = new("github.readiness") { Lifetime = TimeSpan.FromMinutes(5), MaxEntries = 4 };

    public RuntimeCacheOptions Options => CacheOptions;
}
