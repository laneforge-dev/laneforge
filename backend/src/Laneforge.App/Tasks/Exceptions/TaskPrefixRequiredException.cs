namespace Laneforge.App.Tasks.Exceptions;

public sealed class TaskPrefixRequiredException(Guid repositoryId)
    : LaneforgeException(LaneforgeErrorKind.Invalid, "Task prefix required", ErrorCodes.TaskPrefixRequired, $"Repository '{repositoryId}' needs a task prefix before its first task.")
{
    public override IReadOnlyDictionary<string, string> Values { get; } = new ErrorValues { { "repositoryId", repositoryId } };
}
