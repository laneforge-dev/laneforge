using Laneforge.Server.Errors;
using Laneforge.Server.Events;
using Laneforge.Server.Health;
using Laneforge.Server.Sidecar;

namespace Laneforge.Server;

public static class ServerServiceCollectionExtensions
{
    public static IServiceCollection AddServer(this IServiceCollection services)
    {
        services.AddLaneforgeServerServices();
        services.AddProblemDetails(ProblemDetailsSetup.Configure);
        services.AddExceptionHandler<LaneforgeExceptionHandler>();
        services.AddCors();
        services.AddOptions<SidecarOptions>().BindConfiguration(SidecarOptions.Section).ValidateOnStart();
        services.AddOptions<ClientEventStreamOptions>().BindConfiguration(ClientEventStreamOptions.Section).ValidateOnStart();
        services.AddOptions<HealthOptions>().BindConfiguration(HealthOptions.Section);
        return services;
    }
}
