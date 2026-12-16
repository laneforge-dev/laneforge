using Laneforge.Common;
using Laneforge.Common.Abstraction.Runtime;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;

namespace Laneforge.App.UnitTests.Sessions;

internal static class RuntimeServices
{
    public static IRuntimeFactory Create(FakeTimeProvider time) => Build(time).GetRequiredService<IRuntimeFactory>();

    public static IRuntimeCaches Caches(FakeTimeProvider time) => Build(time).GetRequiredService<IRuntimeCaches>();

    private static ServiceProvider Build(FakeTimeProvider time)
    {
        var services = new ServiceCollection();
        services.AddSingleton<TimeProvider>(time);
        services.AddLogging();
        services.AddCommon();
        return services.BuildServiceProvider();
    }
}
