namespace Laneforge.Git.Exceptions;

public sealed class GitHookRejectedException(GitCommand command, string standardError)
    : LaneforgeException(LaneforgeErrorKind.Invalid, "Git hook rejected", GitErrorCodes.HookRejected, $"A Git hook rejected git {command.ToText()}: {standardError}")
{
    public GitCommand Command { get; } = command;
    public string StandardError { get; } = standardError;
}
