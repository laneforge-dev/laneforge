namespace Laneforge.App;

public static class AppServiceCollectionExtensions
{
    public static IServiceCollection AddApp(this IServiceCollection services)
    {
        services.AddLaneforgeAppServices();
        return services;
    }
}
