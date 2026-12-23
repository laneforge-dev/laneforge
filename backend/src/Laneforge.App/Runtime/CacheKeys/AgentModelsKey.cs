using Laneforge.Agents.Models.Catalog;
using Laneforge.Agents.Models.Identity;
using Laneforge.Common.Abstraction.Runtime;
using Laneforge.Common.Runtime;

namespace Laneforge.App.Runtime.CacheKeys;

internal readonly record struct AgentModelsKey(AgentId Agent, AgentSettings Settings) : ICacheKey<AgentModelCatalog>
{
    private static readonly RuntimeCacheOptions CacheOptions = new("agents.models") { Lifetime = TimeSpan.FromHours(24) };

    public RuntimeCacheOptions Options => CacheOptions;
}
