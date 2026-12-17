namespace Laneforge.Git.Exceptions;

public sealed class GitMergeBlockedException(string path, IReadOnlyList<string> conflictedFiles)
    : LaneforgeException(LaneforgeErrorKind.Conflict, "Merge blocked", GitErrorCodes.MergeBlocked, $"The merge in '{path}' would conflict.")
{
    public string Path { get; } = path;
    public IReadOnlyList<string> ConflictedFiles { get; } = conflictedFiles;
    public override IReadOnlyDictionary<string, string> Values { get; } = new ErrorValues { { "path", path } };
}
