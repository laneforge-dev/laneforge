namespace Laneforge.Git.Exceptions;

public sealed class GitOperationInProgressException(string path, GitOperationKind operation)
    : LaneforgeException(LaneforgeErrorKind.Conflict, "Git operation in progress", GitErrorCodes.OperationInProgress, $"A {operation.ToString().ToLowerInvariant()} is in progress in '{path}'.")
{
    public string Path { get; } = path;
    public GitOperationKind Operation { get; } = operation;
    public override IReadOnlyDictionary<string, string> Values { get; } = new ErrorValues { { "path", path }, { "operation", operation.ToString().ToLowerInvariant() } };
}
