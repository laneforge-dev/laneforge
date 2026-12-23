namespace Laneforge.App.Tasks.Exceptions;

public sealed class TaskNotEditableException(Guid taskId)
    : LaneforgeException(LaneforgeErrorKind.Conflict, "Task not editable", ErrorCodes.TaskNotEditable, $"Task '{taskId}' is archived or deleted.")
{
    public override IReadOnlyDictionary<string, string> Values { get; } = new ErrorValues { { "taskId", taskId } };
}
