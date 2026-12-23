namespace Laneforge.App.Tasks.Exceptions;

public sealed class TaskNoIssueException(Guid taskId)
    : LaneforgeException(LaneforgeErrorKind.Conflict, "Task has no issue", ErrorCodes.TaskNoIssue, $"Task '{taskId}' is not linked to a GitHub issue.")
{
    public override IReadOnlyDictionary<string, string> Values { get; } = new ErrorValues { { "taskId", taskId } };
}
