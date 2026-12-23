namespace Laneforge.App.Tasks.Exceptions;

public sealed class TaskChecklistItemNotFoundException(Guid taskId, int index)
    : LaneforgeException(LaneforgeErrorKind.NotFound, "Checklist item not found", ErrorCodes.TaskChecklistItemNotFound, $"Task '{taskId}' has no checklist item {index}.")
{
    public override IReadOnlyDictionary<string, string> Values { get; } = new ErrorValues { { "taskId", taskId }, { "index", index } };
}
