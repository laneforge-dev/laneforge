using System.Diagnostics.CodeAnalysis;
using Laneforge.App.Abstraction.Jobs;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Laneforge.App.Jobs;

internal static class JobServiceCollectionExtensions
{
    public static IServiceCollection AddJob<
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] TJob,
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] TService>(this IServiceCollection services)
        where TJob : PeriodicJob<TService>
        where TService : class, IJobService
    {
        services.TryAddSingleton<JobTrigger<TService>>();
        services.TryAddScoped<TService>();
        services.AddHostedService<TJob>();
        return services;
    }
}
