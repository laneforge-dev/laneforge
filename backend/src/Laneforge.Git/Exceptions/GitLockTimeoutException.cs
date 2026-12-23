namespace Laneforge.Git.Exceptions;

public sealed class GitLockTimeoutException(string path, GitCommand command)
    : LaneforgeException(LaneforgeErrorKind.Unavailable, "Git lock timeout", GitErrorCodes.LockTimeout, $"git {command.ToText()} timed out waiting for the lock on '{path}'.")
{
    public string Path { get; } = path;
    public GitCommand Command { get; } = command;
    public override IReadOnlyDictionary<string, string> Values { get; } = new ErrorValues { { "path", path }, { "command", command.ToText() } };
}
