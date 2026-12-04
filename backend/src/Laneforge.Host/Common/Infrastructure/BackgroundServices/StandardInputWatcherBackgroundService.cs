using Laneforge.Host.Common.Composition.Options;

namespace Laneforge.Host.Common.Infrastructure.BackgroundServices;

[SingletonService(typeof(IHostedService))]
internal sealed partial class StandardInputWatcherBackgroundService(
    IOptions<SidecarOptions> options,
    IHostApplicationLifetime lifetime,
    ILogger<StandardInputWatcherBackgroundService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!options.Value.ExitWhenStandardInputCloses)
        {
            return;
        }

        var readUntilClosed = Task.Run(ReadUntilClosedAsync, CancellationToken.None);
        var stopped = Task.Delay(Timeout.Infinite, stoppingToken);

        if (await Task.WhenAny(readUntilClosed, stopped) == readUntilClosed)
        {
            LogStandardInputClosed();
            lifetime.StopApplication();
        }
    }

    private static async Task ReadUntilClosedAsync()
    {
        await using var input = Console.OpenStandardInput();
        var buffer = new byte[256];
        while (await input.ReadAsync(buffer) > 0)
        {
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Standard input closed, shutting down")]
    private partial void LogStandardInputClosed();
}
