using System.Runtime.Versioning;
using Laneforge.App.Abstraction.Media;
using Laneforge.Common.Abstraction.Processes;

namespace Laneforge.App.Media.Launching;

[SingletonService(typeof(IFileLauncher))]
[SupportedOSPlatform("macos")]
internal sealed class MacFileLauncher(IProcessRunner processes) : IFileLauncher
{
    private const string OpenCommand = "open";
    private const string RevealFlag = "-R";

    public Task OpenAsync(string path, CancellationToken cancellationToken) =>
        DetachedLaunch.StartAsync(processes, OpenCommand, [path], cancellationToken);

    public Task RevealAsync(string path, CancellationToken cancellationToken) =>
        DetachedLaunch.StartAsync(processes, OpenCommand, [RevealFlag, path], cancellationToken);
}
