namespace Laneforge.Server;

public static class ServerServiceCollectionExtensions
{
    public static IServiceCollection AddServer(this IServiceCollection services)
    {
        services.AddLaneforgeServerServices();
        return services;
    }
}
