namespace Laneforge.Core.Abstraction.Git;

internal interface IGitPlatformProfile
{
    IReadOnlyList<string> GlobalArguments { get; }

    IReadOnlyList<TimeSpan> WorktreeRemoveRetryDelays { get; }
}
