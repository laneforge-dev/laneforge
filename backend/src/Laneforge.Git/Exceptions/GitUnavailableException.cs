namespace Laneforge.Git.Exceptions;

public sealed class GitUnavailableException(GitInstallation installation)
    : LaneforgeException(LaneforgeErrorKind.Unavailable, "Git unavailable", GitErrorCodes.Unavailable, installation.Message.Text)
{
    public GitInstallation Installation { get; } = installation;
    public override IReadOnlyDictionary<string, string> Values { get; } = new ErrorValues { { ErrorValues.Reason, installation.Readiness.ToText() }, { "version", installation.Version?.ToString() }, { "minimumVersion", installation.MinimumVersion.ToString() } };
}
