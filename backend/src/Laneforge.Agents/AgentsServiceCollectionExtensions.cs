namespace Laneforge.Agents;

public static class AgentsServiceCollectionExtensions
{
    public static IServiceCollection AddAgents(this IServiceCollection services)
    {
        services.AddLaneforgeAgentsServices();
        return services;
    }
}
