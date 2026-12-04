using System.Runtime.Versioning;

namespace Laneforge.Core.Git.Platform;

[SingletonService(typeof(IGitPlatformProfile))]
[SupportedOSPlatform("windows")]
internal sealed class WindowsGitPlatformProfile : IGitPlatformProfile
{
    public IReadOnlyList<string> GlobalArguments { get; } = ["-c", "core.quotepath=off", "-c", "core.longpaths=true"];

    public IReadOnlyList<TimeSpan> WorktreeRemoveRetryDelays { get; } =
    [
        TimeSpan.FromMilliseconds(250),
        TimeSpan.FromMilliseconds(500),
        TimeSpan.FromSeconds(1)
    ];
}
