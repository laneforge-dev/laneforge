namespace Laneforge.Git.Exceptions;

public sealed class BareRepositoryException(string path)
    : LaneforgeException(LaneforgeErrorKind.Invalid, "Bare repository not supported", GitErrorCodes.RepositoryBare, $"Repository '{path}' is bare. Bare repositories are not supported.")
{
    public string Path { get; } = path;
    public override IReadOnlyDictionary<string, string> Values { get; } = new ErrorValues { { "path", path } };
}
