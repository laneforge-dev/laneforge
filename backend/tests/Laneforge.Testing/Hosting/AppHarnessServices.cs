using Laneforge.Agents.Abstraction;
using Laneforge.Common.Abstraction.Environment;
using Laneforge.Common.Abstraction.Paths;
using Laneforge.Git.Abstraction;
using Laneforge.Git.Abstraction.GitHub;
using Laneforge.Git.Abstraction.Overlaps;
using Laneforge.Testing.Agents;
using Laneforge.Testing.Environment;
using Laneforge.Testing.Fakes;
using Laneforge.Testing.Git;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Laneforge.Testing.Hosting;

internal static class AppHarnessServices
{
    public static void Replace(IServiceCollection services, string dataRoot, FakeTimeProvider time, AppHarnessBuilder builder)
    {
        services.RemoveAll<ILaneforgeDirectories>();
        services.AddSingleton<ILaneforgeDirectories>(new FakeLaneforgeDirectories(dataRoot));
        services.RemoveAll<IUserEnvironment>();
        services.AddSingleton<IUserEnvironment>(new TestUserEnvironment(Path.Combine(dataRoot, "user")));
        services.RemoveAll<TimeProvider>();
        services.AddSingleton<TimeProvider>(time);
        services.AddSingleton(time);
        if (!builder.UsesRealGit)
        {
            services.RemoveAll<IGit>();
            services.AddSingleton<IGit>(builder.Git);
            services.AddSingleton(builder.Git);
            services.RemoveAll<IConflictRadar>();
            services.AddSingleton<IConflictRadar>(builder.Radar);
            services.AddSingleton(builder.Radar);
        }

        services.RemoveAll<IGitHub>();
        services.AddSingleton<IGitHub>(builder.GitHub);
        services.AddSingleton(builder.GitHub);

        services.RemoveAll<IAgentFactory>();
        services.AddSingleton<IAgentFactory>(new FakeAgentFactory([.. builder.Agents]));
    }
}
