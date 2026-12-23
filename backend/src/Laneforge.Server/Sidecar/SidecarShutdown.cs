using Laneforge.Common.Abstraction.Processes;

namespace Laneforge.Server.Sidecar;

[SingletonService]
internal sealed partial class SidecarShutdown(IOwnedProcesses processes, ILogger<SidecarShutdown> logger)
{
    public async Task WaitAsync(WebApplication app)
    {
        try
        {
            await app.WaitForShutdownAsync();
        }
        catch (Exception exception) when (app.Lifetime.ApplicationStopping.IsCancellationRequested)
        {
            LogIncomplete(exception);
        }

        await processes.CloseAsync();
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "The host did not stop in time, ending the remaining agent processes")]
    private partial void LogIncomplete(Exception exception);
}
