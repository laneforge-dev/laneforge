namespace Laneforge.Git.Exceptions;

public sealed class RepositoryFolderNotFoundException(string path)
    : LaneforgeException(LaneforgeErrorKind.Invalid, "Repository folder not found", GitErrorCodes.RepositoryPathNotFound, $"Folder '{path}' does not exist.")
{
    public string Path { get; } = path;
    public override IReadOnlyDictionary<string, string> Values { get; } = new ErrorValues { { "path", path } };
}
