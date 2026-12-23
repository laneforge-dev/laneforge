namespace Laneforge.App.Tasks.Exceptions;

public sealed class TaskOtherRepositoryException(Guid taskId, Guid otherTaskId)
    : LaneforgeException(LaneforgeErrorKind.Invalid, "Tasks in different repositories", ErrorCodes.TaskOtherRepository, $"Task '{otherTaskId}' is not in the repository of task '{taskId}'.")
{
    public override IReadOnlyDictionary<string, string> Values { get; } = new ErrorValues { { "taskId", taskId }, { "otherTaskId", otherTaskId } };
}
