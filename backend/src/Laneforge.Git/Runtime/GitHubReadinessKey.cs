namespace Laneforge.Git.Runtime;

internal readonly record struct GitHubReadinessKey(string ExecutablePath) : ICacheKey<GitHubInstallation>
{
    public static RuntimeCacheOptions Options { get; } = new("github.readiness") { Lifetime = TimeSpan.FromMinutes(5), MaxEntries = 4 };
}
