using System.Text.Json;
using Laneforge.Contracts.Features.LiveSessions.Models;
using Laneforge.Host.Common.Infrastructure.Security;
using Laneforge.Host.Features.LiveSessions.Options;

namespace Laneforge.Host.Features.LiveSessions.BackgroundServices;

[SingletonService(typeof(IHostedService))]
internal sealed partial class HookDiscoveryFileService(
    ServerAddress serverAddress,
    HookToken hookToken,
    IOptions<LiveSessionOptions> options,
    IHostApplicationLifetime lifetime,
    ILogger<HookDiscoveryFileService> logger) : IHostedService
{
    private const UnixFileMode OwnerOnly = UnixFileMode.UserRead | UnixFileMode.UserWrite;

    public Task StartAsync(CancellationToken cancellationToken)
    {
        lifetime.ApplicationStarted.Register(Write);
        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        Delete();
        return Task.CompletedTask;
    }

    private void Write()
    {
        var path = options.Value.DiscoveryFilePath;
        var temporaryPath = $"{path}.{Environment.ProcessId}.tmp";
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.Delete(temporaryPath);
            var streamOptions = new FileStreamOptions { Mode = FileMode.CreateNew, Access = FileAccess.Write };
            if (!OperatingSystem.IsWindows())
            {
                streamOptions.UnixCreateMode = OwnerOnly;
            }

            using (var stream = new FileStream(temporaryPath, streamOptions))
            {
                JsonSerializer.Serialize(
                    stream,
                    new HookDiscoveryContract(serverAddress.Port, hookToken.Value),
                    LaneforgeJsonContext.Default.HookDiscoveryContract);
            }

            File.Move(temporaryPath, path, overwrite: true);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            LogWriteFailed(path, exception);
        }
    }

    private void Delete()
    {
        var path = options.Value.DiscoveryFilePath;
        try
        {
            if (File.Exists(path) && File.ReadAllText(path).Contains(hookToken.Value, StringComparison.Ordinal))
            {
                File.Delete(path);
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            LogDeleteFailed(path, exception);
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Writing the hook discovery file {Path} failed")]
    private partial void LogWriteFailed(string path, Exception exception);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Deleting the hook discovery file {Path} failed")]
    private partial void LogDeleteFailed(string path, Exception exception);
}
