namespace Laneforge.Git.Exceptions;

public sealed class GitLocalChangesException(string path, IReadOnlyList<string> files)
    : LaneforgeException(LaneforgeErrorKind.Conflict, "Local changes", GitErrorCodes.LocalChanges, $"Local changes in '{path}' would be overwritten.")
{
    public string Path { get; } = path;
    public IReadOnlyList<string> Files { get; } = files;
    public override IReadOnlyDictionary<string, string> Values { get; } = new ErrorValues { { "path", path } };
}
