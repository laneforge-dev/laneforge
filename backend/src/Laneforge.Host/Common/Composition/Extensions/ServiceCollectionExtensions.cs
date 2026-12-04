using Laneforge.Host.Common.Behaviours;

namespace Laneforge.Host.Common.Composition.Extensions;

internal static class ServiceCollectionExtensions
{
    extension(IServiceCollection services)
    {
        internal IServiceCollection AddLaneforgeMediator()
        {
            services.AddMediator(options =>
            {
                options.ServiceLifetime = ServiceLifetime.Scoped;
                options.GenerateTypesAsInternal = true;
                options.PipelineBehaviors =
                [
                    typeof(LoggingBehaviour<,>),
                    typeof(ValidationBehaviour<,>)
                ];
            });

            return services;
        }
    }
}
