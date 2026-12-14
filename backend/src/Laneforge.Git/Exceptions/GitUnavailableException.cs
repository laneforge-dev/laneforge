namespace Laneforge.Git.Exceptions;

public sealed class GitUnavailableException(GitInstallation installation)
    : LaneforgeException(LaneforgeErrorKind.Unavailable, "Git unavailable", GitErrorCodes.Unavailable, installation.Message)
{
    public GitInstallation Installation { get; } = installation;
}
