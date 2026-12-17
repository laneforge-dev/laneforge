using System.Runtime.Versioning;

namespace Laneforge.Git.Process;

[SingletonService(typeof(IGitPlatform))]
[UnsupportedOSPlatform("windows")]
internal sealed class UnixGitPlatform : IGitPlatform
{
    public IReadOnlyList<string> GlobalArguments { get; } = ["-c", "core.quotepath=off", "-c", "color.ui=false"];

    public IReadOnlyList<TimeSpan> WorktreeRemoveRetryDelays { get; } = [];

    public IReadOnlyList<string> KnownDirectories { get; } = ["/opt/homebrew/bin", "/usr/local/bin", "/usr/bin"];

    public IReadOnlyList<string> GitHubKnownDirectories { get; } = ["/opt/homebrew/bin", "/usr/local/bin", "/usr/bin"];
}
