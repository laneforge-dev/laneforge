using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.Common;

public static class CommonServiceCollectionExtensions
{
    public static IServiceCollection AddCommon(this IServiceCollection services)
    {
        services.AddLaneforgeCommonServices();
        return services;
    }
}
