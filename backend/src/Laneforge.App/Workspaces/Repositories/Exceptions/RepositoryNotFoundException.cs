namespace Laneforge.App.Workspaces.Repositories.Exceptions;

public sealed class RepositoryNotFoundException(Guid repositoryId)
    : LaneforgeException(LaneforgeErrorKind.NotFound, "Repository not found", ErrorCodes.RepositoryNotFound, $"Repository '{repositoryId}' was not found.")
{
    public Guid RepositoryId { get; } = repositoryId;
    public override IReadOnlyDictionary<string, string> Values { get; } = new ErrorValues { { "repositoryId", repositoryId } };
}
