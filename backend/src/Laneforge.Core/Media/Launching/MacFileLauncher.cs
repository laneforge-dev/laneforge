using System.Diagnostics;
using System.Runtime.Versioning;
using Laneforge.Core.Abstraction.Media;

namespace Laneforge.Core.Media.Launching;

[SingletonService(typeof(IFileLauncher))]
[UnsupportedOSPlatform("windows")]
internal sealed class MacFileLauncher : IFileLauncher
{
    private const string OpenCommand = "open";

    public Task OpenAsync(string path, CancellationToken cancellationToken) => StartAsync(CreateOpen(path), cancellationToken);

    public Task RevealAsync(string path, CancellationToken cancellationToken) => StartAsync(CreateReveal(path), cancellationToken);

    internal static ProcessStartInfo CreateOpen(string path) => Create([path]);

    internal static ProcessStartInfo CreateReveal(string path) => Create(["-R", path]);

    private static ProcessStartInfo Create(IReadOnlyList<string> arguments)
    {
        var startInfo = new ProcessStartInfo(OpenCommand) { UseShellExecute = false, CreateNoWindow = true };
        foreach (var argument in arguments)
        {
            startInfo.ArgumentList.Add(argument);
        }

        return startInfo;
    }

    private static Task StartAsync(ProcessStartInfo startInfo, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        using var process = Process.Start(startInfo);
        return Task.CompletedTask;
    }
}
