using Laneforge.Migrations.Abstraction.Ef;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.Migrations.IntegrationTests.Support;

internal static class MigrationsHarness
{
    public static ToolHarness Create(RecordingDotnetEf ef) =>
        new(MigrationsApp.RunAsync, services => services.AddSingleton<IDotnetEf>(ef));
}
