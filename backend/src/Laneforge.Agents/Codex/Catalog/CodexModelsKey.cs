using Laneforge.Common.Abstraction.Runtime;
using Laneforge.Common.Runtime;

namespace Laneforge.Agents.Codex.Catalog;

internal readonly record struct CodexModelsKey(string Home) : ICacheKey<CodexModelList>
{
    private static readonly RuntimeCacheOptions CacheOptions = new("codex.models") { Lifetime = TimeSpan.FromHours(24) };

    public RuntimeCacheOptions Options => CacheOptions;
}
