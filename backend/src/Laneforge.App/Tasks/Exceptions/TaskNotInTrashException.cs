namespace Laneforge.App.Tasks.Exceptions;

public sealed class TaskNotInTrashException(Guid taskId)
    : LaneforgeException(LaneforgeErrorKind.Conflict, "Task not in trash", ErrorCodes.TaskNotInTrash, $"Task '{taskId}' is not in the trash.")
{
    public override IReadOnlyDictionary<string, string> Values { get; } = new ErrorValues { { "taskId", taskId } };
}
