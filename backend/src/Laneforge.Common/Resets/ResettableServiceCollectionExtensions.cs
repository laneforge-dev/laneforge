using Laneforge.Common.Abstraction.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.Common.Resets;

public static class ResettableServiceCollectionExtensions
{
    public static IServiceCollection AddResettable<TService>(this IServiceCollection services) where TService : class
    {
        services.AddSingleton<IResettableState>(static provider => new ResettableService(provider.GetRequiredService<TService>()));
        return services;
    }
}
