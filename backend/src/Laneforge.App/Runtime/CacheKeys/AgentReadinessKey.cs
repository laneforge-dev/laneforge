using Laneforge.Agents.Models.Identity;
using Laneforge.App.AgentCatalog;
using Laneforge.Common.Abstraction.Runtime;
using Laneforge.Common.Runtime;

namespace Laneforge.App.Runtime.CacheKeys;

internal readonly record struct AgentReadinessKey(AgentId Agent, AgentSettings Settings) : ICacheKey<AgentCondition>
{
    private static readonly RuntimeCacheOptions CacheOptions = new("agents.readiness") { Lifetime = TimeSpan.FromMinutes(5) };

    public RuntimeCacheOptions Options => CacheOptions;
}
