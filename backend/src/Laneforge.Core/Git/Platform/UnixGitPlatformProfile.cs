using System.Runtime.Versioning;

namespace Laneforge.Core.Git.Platform;

[SingletonService(typeof(IGitPlatformProfile))]
[UnsupportedOSPlatform("windows")]
internal sealed class UnixGitPlatformProfile : IGitPlatformProfile
{
    public IReadOnlyList<string> GlobalArguments { get; } = ["-c", "core.quotepath=off"];

    public IReadOnlyList<TimeSpan> WorktreeRemoveRetryDelays { get; } = [];
}
