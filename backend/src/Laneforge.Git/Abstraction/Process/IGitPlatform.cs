namespace Laneforge.Git.Abstraction.Process;

internal interface IGitPlatform
{
    IReadOnlyList<string> GlobalArguments { get; }

    IReadOnlyList<TimeSpan> WorktreeRemoveRetryDelays { get; }

    IReadOnlyList<string> KnownDirectories { get; }

    IReadOnlyList<string> GitHubKnownDirectories { get; }
}
