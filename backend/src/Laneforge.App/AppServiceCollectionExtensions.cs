using Laneforge.App.Abstraction.Events;
using Laneforge.App.Events;
using Laneforge.App.Jobs;
using Laneforge.App.Mediator;
using Laneforge.App.Persistence.Connections;
using Laneforge.App.Persistence.Operations;

namespace Laneforge.App;

public static class AppServiceCollectionExtensions
{
    public static IServiceCollection AddApp(this IServiceCollection services)
    {
        services.AddLaneforgeAppServices();
        services.AddSingleton<IClientEventPublisher>(static provider => provider.GetRequiredService<ClientEventStream>());
        services.AddOptions<StoreOptions>()
            .BindConfiguration(StoreOptions.Section)
            .ValidateOnStart();
        services.AddOptions<ClientEventOptions>()
            .BindConfiguration(ClientEventOptions.Section)
            .ValidateOnStart();
        services.AddMediator(options =>
        {
            options.ServiceLifetime = ServiceLifetime.Scoped;
            options.GenerateTypesAsInternal = true;
            options.PipelineBehaviors =
            [
                typeof(ObservabilityBehaviour<,>),
                typeof(ValidationBehaviour<,>)
            ];
        });
        services.AddJob<OperationRecoveryJob, OperationRecovery>();
        return services;
    }
}
