using Laneforge.App.Abstraction;
using Laneforge.App.Abstraction.Startup;
using Laneforge.App.IntegrationTests.Support;
using Laneforge.App.Startup;
using Laneforge.Testing.Hosting;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.App.IntegrationTests.Startup;

public sealed class AppStartupTests
{
    [Fact]
    public async Task Startup_runs_its_stages_in_order_and_opens_the_gate_last()
    {
        var log = new StartupLog();
        await using var harness = AppHarness.Create()
            .WithDatabaseSetup(path =>
            {
                using var connection = Database.Open(Path.GetDirectoryName(path)!);
                connection.Execute("INSERT INTO operations (id, state, created_at, updated_at, attempts) VALUES ('0193e0a0-0000-7000-8000-000000000001', 'preparing', '2026-01-01T00:00:00.0000000+00:00', '2026-01-01T00:00:00.0000000+00:00', 0);");
            })
            .WithServices(services => services
                .AddSingleton(log)
                .AddScoped<IStartupRecovery, WorkspacesRecovery>()
                .AddScoped<IStartupRecovery, SessionsRecovery>()
                .AddSingleton<IAppStateLoader, RecordingLoader>())
            .Build();

        await harness.InitializeAsync();

        log.Steps.Should().Equal(
            "Sessions installation=1 operations=0 gate=False",
            "Workspaces installation=1 operations=0 gate=False",
            "Loader gate=False");
        harness.Services.GetRequiredService<AppStartupGate>().WaitAsync(TestContext.Current.CancellationToken).IsCompleted.Should().BeTrue();
    }

    [Fact]
    public async Task Second_start_throws()
    {
        await using var harness = AppHarness.Create().Build();
        await harness.InitializeAsync();

        var act = () => harness.Services.GetRequiredService<IAppStartup>().StartAsync(TestContext.Current.CancellationToken);

        await act.Should().ThrowAsync<InvalidOperationException>();
    }
}
