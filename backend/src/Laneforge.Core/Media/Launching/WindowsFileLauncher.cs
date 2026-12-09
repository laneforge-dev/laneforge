using System.Diagnostics;
using System.Runtime.Versioning;
using Laneforge.Core.Abstraction.Media;

namespace Laneforge.Core.Media.Launching;

[SingletonService(typeof(IFileLauncher))]
[SupportedOSPlatform("windows")]
internal sealed class WindowsFileLauncher : IFileLauncher
{
    public Task OpenAsync(string path, CancellationToken cancellationToken) => StartAsync(CreateOpen(path), cancellationToken);

    public Task RevealAsync(string path, CancellationToken cancellationToken) => StartAsync(CreateReveal(path), cancellationToken);

    internal static ProcessStartInfo CreateOpen(string path) =>
        new(path) { UseShellExecute = true, Verb = "open", WorkingDirectory = Path.GetDirectoryName(path) ?? "" };

    internal static ProcessStartInfo CreateReveal(string path) =>
        new(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe"))
        {
            Arguments = $"/select,\"{path}\"",
            UseShellExecute = false,
            CreateNoWindow = true
        };

    private static Task StartAsync(ProcessStartInfo startInfo, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        using var process = Process.Start(startInfo);
        return Task.CompletedTask;
    }
}
