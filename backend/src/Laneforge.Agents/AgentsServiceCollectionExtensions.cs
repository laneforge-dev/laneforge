using Laneforge.Agents.Claude;
using Laneforge.Agents.Codex;
using Laneforge.Agents.Common.Observed;

namespace Laneforge.Agents;

public static class AgentsServiceCollectionExtensions
{
    public static IServiceCollection AddAgents(this IServiceCollection services)
    {
        services.AddLaneforgeAgentsServices();
        services.AddOptions<ClaudeOptions>().BindConfiguration(ClaudeOptions.Section).ValidateOnStart();
        services.AddOptions<CodexOptions>().BindConfiguration(CodexOptions.Section).ValidateOnStart();
        services.AddOptions<ObservedOptions>().BindConfiguration(ObservedOptions.Section).ValidateOnStart();
        return services;
    }
}
