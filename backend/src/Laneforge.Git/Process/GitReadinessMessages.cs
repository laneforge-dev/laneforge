using Laneforge.Git.Texts;

namespace Laneforge.Git.Process;

internal static class GitReadinessMessages
{
    public static readonly DisplayText NotFound = DisplayText.Plain(GitTextCodes.GitNotFound, "Git was not found. Install Git, then check again.");

    public static DisplayText Ready(Version version) =>
        new(GitTextCodes.GitReady, $"Git {version} is ready.", new ErrorValues { { "version", version.ToString() } });

    public static DisplayText TooOld(Version version, Version minimum) =>
        new(
            GitTextCodes.GitTooOld,
            $"Git {version} is too old. Laneforge needs Git {minimum} or newer.",
            new ErrorValues { { "version", version.ToString() }, { "minimumVersion", minimum.ToString() } });
}
