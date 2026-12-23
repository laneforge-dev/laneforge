namespace Laneforge.App.Workspaces.Repositories.Exceptions;

public sealed class TaskPrefixInUseException(Guid repositoryId)
    : LaneforgeException(LaneforgeErrorKind.Conflict, "Task prefix in use", ErrorCodes.TaskPrefixInUse, "The last task prefix can only be removed while the repository has no tasks, including archived and trashed ones.")
{
    public override IReadOnlyDictionary<string, string> Values { get; } = new ErrorValues { { "repositoryId", repositoryId } };
}
