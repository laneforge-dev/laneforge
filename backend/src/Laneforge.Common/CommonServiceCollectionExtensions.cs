using Laneforge.Common.Abstraction.Executables;
using Laneforge.Common.Abstraction.Runtime;
using Laneforge.Common.Executables;
using Laneforge.Common.Processes;
using Laneforge.Common.Resets;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Laneforge.Common;

public static class CommonServiceCollectionExtensions
{
    public static IServiceCollection AddCommon(this IServiceCollection services)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddLaneforgeCommonServices();
        services.AddResettable<IRuntimeCaches>();
        services.AddResettable<IExecutableLocator>();
        services.AddOptions<ProcessOptions>()
            .BindConfiguration(ProcessOptions.Section)
            .ValidateOnStart();
        services.AddOptions<ExecutableOptions>()
            .BindConfiguration(ExecutableOptions.Section)
            .ValidateOnStart();
        return services;
    }
}
