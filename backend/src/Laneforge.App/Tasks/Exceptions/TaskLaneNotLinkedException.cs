namespace Laneforge.App.Tasks.Exceptions;

public sealed class TaskLaneNotLinkedException(Guid laneId, Guid taskId)
    : LaneforgeException(LaneforgeErrorKind.NotFound, "Lane not linked", ErrorCodes.TaskLaneNotLinked, $"Lane '{laneId}' is not linked to task '{taskId}'.")
{
    public override IReadOnlyDictionary<string, string> Values { get; } = new ErrorValues { { "laneId", laneId }, { "taskId", taskId } };
}
