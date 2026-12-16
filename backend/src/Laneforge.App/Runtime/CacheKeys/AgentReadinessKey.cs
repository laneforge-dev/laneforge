using Laneforge.Agents.Models.Identity;
using Laneforge.App.AgentCatalog;
using Laneforge.Common.Abstraction.Runtime;
using Laneforge.Common.Runtime;

namespace Laneforge.App.Runtime.CacheKeys;

internal readonly record struct AgentReadinessKey(AgentId Agent, AgentSettings Settings) : ICacheKey<AgentCondition>
{
    public static RuntimeCacheOptions Options { get; } = new("agents.readiness") { Lifetime = TimeSpan.FromMinutes(5) };
}
