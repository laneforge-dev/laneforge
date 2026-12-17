namespace Laneforge.Git.Exceptions;

public sealed class GitHubCommandException(GhCommand command, int exitCode, string standardError)
    : LaneforgeException(LaneforgeErrorKind.Failed, "GitHub command failed", GitErrorCodes.GitHubCommandFailed, $"gh {command.ToText()} exited with code {exitCode}: {standardError}")
{
    public GhCommand Command { get; } = command;
    public int ExitCode { get; } = exitCode;
    public string StandardError { get; } = standardError;
    public override IReadOnlyDictionary<string, string> Values { get; } = new ErrorValues { { "command", command.ToText() }, { "exitCode", exitCode }, { ErrorValues.Detail, standardError } };
}
