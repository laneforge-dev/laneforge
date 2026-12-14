using Laneforge.Agents.Abstraction;
using Laneforge.Common.Abstraction.Paths;
using Laneforge.Git.Abstraction;
using Laneforge.Testing.Agents;
using Laneforge.Testing.Fakes;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Laneforge.Testing.Hosting;

internal static class AppHarnessServices
{
    public static void Replace(IServiceCollection services, string dataRoot, FakeTimeProvider time, AppHarnessBuilder builder)
    {
        services.RemoveAll<ILaneforgeDirectories>();
        services.AddSingleton<ILaneforgeDirectories>(new FakeLaneforgeDirectories(dataRoot));
        services.RemoveAll<TimeProvider>();
        services.AddSingleton<TimeProvider>(time);
        services.AddSingleton(time);
        if (!builder.UsesRealGit)
        {
            services.RemoveAll<IGit>();
            services.AddSingleton<IGit>(builder.Git);
            services.AddSingleton(builder.Git);
        }

        services.RemoveAll<IAgentFactory>();
        services.AddSingleton<IAgentFactory>(new FakeAgentFactory([.. builder.Agents]));
    }
}
