namespace Laneforge.Git.Exceptions;

public sealed class GitCommandNotTransactionalException(GitCommand command)
    : LaneforgeException(LaneforgeErrorKind.Failed, "Git command not transactional", GitErrorCodes.NotTransactional, $"git {command.ToText()} cannot run inside a transaction.")
{
    public GitCommand Command { get; } = command;
    public override IReadOnlyDictionary<string, string> Values { get; } = new ErrorValues { { "command", command.ToText() } };
}
