namespace Laneforge.Git.Exceptions;

public sealed class GitPathNotFoundException(string revision, string path)
    : LaneforgeException(LaneforgeErrorKind.NotFound, "Path not found", GitErrorCodes.PathNotFound, $"Path '{path}' does not exist at revision '{revision}'.")
{
    public string Revision { get; } = revision;
    public string Path { get; } = path;
}
