using Laneforge.Agents.Claude;
using Laneforge.Agents.Claude.UsageLimits;
using Laneforge.Agents.Codex;
using Laneforge.Agents.Common.Observed;
using Laneforge.Common.Resets;

namespace Laneforge.Agents;

public static class AgentsServiceCollectionExtensions
{
    public static IServiceCollection AddAgents(this IServiceCollection services)
    {
        services.AddLaneforgeAgentsServices();
        services.AddResettable<ObservedCatalog>();
        services.AddResettable<ClaudeUsageLimits>();
        services.AddOptions<ClaudeOptions>().BindConfiguration(ClaudeOptions.Section).ValidateOnStart();
        services.AddOptions<CodexOptions>().BindConfiguration(CodexOptions.Section).ValidateOnStart();
        services.AddOptions<ObservedOptions>().BindConfiguration(ObservedOptions.Section).ValidateOnStart();
        return services;
    }
}
