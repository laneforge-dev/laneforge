using Laneforge.App.Abstraction.Startup;
using Laneforge.App.Startup;

namespace Laneforge.App.IntegrationTests.Startup;

internal sealed class RecordingLoader(StartupLog log, AppStartupGate gate) : IAppStateLoader
{
    public Task LoadAsync(CancellationToken cancellationToken)
    {
        log.Steps.Add($"Loader gate={gate.WaitAsync(CancellationToken.None).IsCompleted}");
        return Task.CompletedTask;
    }
}
