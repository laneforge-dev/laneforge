using Laneforge.Common.Abstraction.Memory;

namespace Laneforge.Server.Sidecar;

[SingletonService(typeof(IHostedService))]
internal sealed partial class StandardInputWatcher(
    IOptions<SidecarOptions> options,
    IBufferPool buffers,
    IHostApplicationLifetime lifetime,
    ILogger<StandardInputWatcher> logger) : BackgroundService
{
    private const int BufferSize = 256;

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

    private async Task ReadUntilClosedAsync()
    {
        await using var input = Console.OpenStandardInput();
        using var buffer = buffers.Rent<byte>(BufferSize);
        var memory = buffer.GetMemory(BufferSize);
        while (await input.ReadAsync(memory) > 0)
        {
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Standard input closed, shutting down")]
    private partial void LogStandardInputClosed();
}
