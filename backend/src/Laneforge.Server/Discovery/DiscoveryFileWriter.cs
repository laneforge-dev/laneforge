using System.Text.Json;
using Laneforge.Common.Abstraction.Paths;
using Laneforge.Contracts.Discovery;
using Laneforge.Contracts.Json;
using Laneforge.Server.Security;

namespace Laneforge.Server.Discovery;

[SingletonService]
internal sealed partial class DiscoveryFileWriter(
    ServerAddress address,
    ClientTokens tokens,
    ILaneforgeDirectories directories,
    IHostApplicationLifetime lifetime,
    ILogger<DiscoveryFileWriter> logger)
{
    private const UnixFileMode OwnerOnly = UnixFileMode.UserRead | UnixFileMode.UserWrite;

    public void Write()
    {
        var path = Path();
        var temporary = $"{path}.{Environment.ProcessId}.tmp";
        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path)!);
        var options = new FileStreamOptions { Mode = FileMode.Create, Access = FileAccess.Write };
        if (!OperatingSystem.IsWindows())
        {
            options.UnixCreateMode = OwnerOnly;
        }

        using (var stream = new FileStream(temporary, options))
        {
            JsonSerializer.Serialize(
                stream,
                new DiscoveryFileContents(address.Port, tokens.CliToken, Environment.ProcessId),
                ContractsJsonContext.Default.DiscoveryFileContents);
        }

        File.Move(temporary, path, overwrite: true);
        lifetime.ApplicationStopping.Register(Delete);
    }

    private string Path() =>
        Environment.GetEnvironmentVariable(DiscoveryFile.PathVariable) is { Length: > 0 } overridden
            ? overridden
            : directories.DiscoveryFile;

    private void Delete()
    {
        var path = Path();
        try
        {
            if (!File.Exists(path))
            {
                return;
            }

            using (var stream = File.OpenRead(path))
            {
                var contents = JsonSerializer.Deserialize(stream, ContractsJsonContext.Default.DiscoveryFileContents);
                if (contents?.ProcessId != Environment.ProcessId)
                {
                    return;
                }
            }

            File.Delete(path);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException)
        {
            LogDeleteFailed(exception, path);
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not delete the discovery file {Path}")]
    private partial void LogDeleteFailed(Exception exception, string path);
}
