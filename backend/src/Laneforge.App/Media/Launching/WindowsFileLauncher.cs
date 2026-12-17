using System.Runtime.Versioning;
using Laneforge.App.Abstraction.Media;
using Laneforge.Common.Abstraction.Processes;

namespace Laneforge.App.Media.Launching;

[SingletonService(typeof(IFileLauncher))]
[SupportedOSPlatform("windows")]
internal sealed class WindowsFileLauncher(IProcessRunner processes) : IFileLauncher
{
    private const string SelectPrefix = "/select,";

    private static string Explorer => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe");

    public Task OpenAsync(string path, CancellationToken cancellationToken) =>
        DetachedLaunch.StartAsync(processes, Explorer, [path], cancellationToken);

    public Task RevealAsync(string path, CancellationToken cancellationToken) =>
        DetachedLaunch.StartAsync(processes, Explorer, [SelectPrefix + path], cancellationToken);
}
