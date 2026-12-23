using Laneforge.App.Abstraction;
using Laneforge.App.Abstraction.Startup;
using Laneforge.App.Persistence.Migrations;
using Laneforge.App.Persistence.Models;
using Laneforge.App.Persistence.Operations;

namespace Laneforge.App.Startup;

[SingletonService(typeof(IAppStartup))]
internal sealed partial class AppStartup(
    MigrationRunner migrations,
    InstallationSeeder installation,
    IServiceScopeFactory scopes,
    IEnumerable<IAppStateLoader> loaders,
    AppStartupGate gate,
    ILogger<AppStartup> logger) : IAppStartup
{
    private int _started;

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        if (Interlocked.Exchange(ref _started, 1) == 1)
        {
            throw new InvalidOperationException("The app was already started.");
        }

        await migrations.RunAsync(cancellationToken);
        installation.EnsureRow();
        await using (var scope = scopes.CreateAsyncScope())
        {
            await scope.ServiceProvider.GetRequiredService<OperationRecovery>().RunAsync(cancellationToken);
        }

        await RecoverAsync(StartupRecoveryStage.Sessions, cancellationToken);
        await RecoverAsync(StartupRecoveryStage.Workspaces, cancellationToken);

        foreach (var loader in loaders)
        {
            await loader.LoadAsync(cancellationToken);
        }

        gate.Open();
        LogStarted();
    }

    private async Task RecoverAsync(StartupRecoveryStage stage, CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        foreach (var recovery in scope.ServiceProvider.GetServices<IStartupRecovery>())
        {
            if (recovery.Stage == stage)
            {
                await recovery.RecoverAsync(cancellationToken);
            }
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Laneforge app started")]
    private partial void LogStarted();
}
