namespace Laneforge.App.Tasks.Exceptions;

public sealed class TaskNotFoundException(Guid taskId)
    : LaneforgeException(LaneforgeErrorKind.NotFound, "Task not found", ErrorCodes.TaskNotFound, $"Task '{taskId}' was not found.")
{
    public Guid TaskId { get; } = taskId;

    public override IReadOnlyDictionary<string, string> Values { get; } = new ErrorValues { { "taskId", taskId } };
}
