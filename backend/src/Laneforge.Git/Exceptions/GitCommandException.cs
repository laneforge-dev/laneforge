namespace Laneforge.Git.Exceptions;

public sealed class GitCommandException(GitCommand command, int exitCode, string standardError)
    : LaneforgeException(LaneforgeErrorKind.Failed, "Git command failed", GitErrorCodes.CommandFailed, $"git {command.ToText()} exited with code {exitCode}: {standardError}")
{
    public GitCommand Command { get; } = command;
    public int ExitCode { get; } = exitCode;
    public string StandardError { get; } = standardError;
    public override IReadOnlyDictionary<string, string> Values { get; } = new ErrorValues { { "command", command.ToText() }, { "exitCode", exitCode }, { ErrorValues.Detail, standardError } };
}
