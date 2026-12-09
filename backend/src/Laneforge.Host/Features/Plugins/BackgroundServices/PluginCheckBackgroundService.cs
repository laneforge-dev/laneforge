using Laneforge.Host.Features.Plugins.Options;
using Laneforge.Host.Features.Plugins.Services;

namespace Laneforge.Host.Features.Plugins.BackgroundServices;

[SingletonService(typeof(IHostedService))]
internal sealed partial class PluginCheckBackgroundService(
    PluginStatusService plugins,
    IOptions<PluginStatusOptions> options,
    ILogger<PluginCheckBackgroundService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!options.Value.CheckOnStart)
        {
            return;
        }

        await Task.Yield();
        try
        {
            await plugins.CheckAsync(stoppingToken);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
        }
        catch (Exception exception)
        {
            LogCheckFailed(exception);
        }
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Plugin status check failed")]
    private partial void LogCheckFailed(Exception exception);
}
