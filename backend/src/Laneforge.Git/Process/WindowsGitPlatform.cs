using System.Runtime.Versioning;

namespace Laneforge.Git.Process;

[SingletonService(typeof(IGitPlatform))]
[SupportedOSPlatform("windows")]
internal sealed class WindowsGitPlatform : IGitPlatform
{
    public IReadOnlyList<string> GlobalArguments { get; } =
        ["-c", "core.quotepath=off", "-c", "core.longpaths=true", "-c", "color.ui=false"];

    public IReadOnlyList<TimeSpan> WorktreeRemoveRetryDelays { get; } =
        [TimeSpan.FromMilliseconds(250), TimeSpan.FromMilliseconds(500), TimeSpan.FromSeconds(1)];

    public IReadOnlyList<string> KnownDirectories { get; } =
    [
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Git", "cmd"),
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Git", "cmd"),
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "Git", "cmd"),
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "scoop", "shims")
    ];

    public IReadOnlyList<string> GitHubKnownDirectories { get; } =
    [
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "GitHub CLI"),
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "GitHub CLI"),
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "scoop", "shims")
    ];
}
