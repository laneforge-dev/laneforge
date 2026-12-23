namespace Laneforge.App.Workspaces.Repositories.Exceptions;

public sealed class RepositoryNotFoundException(Guid repositoryId)
    : LaneforgeException(LaneforgeErrorKind.NotFound, "Repository not found", ErrorCodes.RepositoryNotFound, "This repository no longer exists.")
{
    public Guid RepositoryId { get; } = repositoryId;
    public override IReadOnlyDictionary<string, string> Values { get; } = new ErrorValues { { "repositoryId", repositoryId } };
}
