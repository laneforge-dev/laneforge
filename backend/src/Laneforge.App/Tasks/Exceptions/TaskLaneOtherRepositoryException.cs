namespace Laneforge.App.Tasks.Exceptions;

public sealed class TaskLaneOtherRepositoryException(Guid laneId, Guid taskId)
    : LaneforgeException(LaneforgeErrorKind.Invalid, "Lane in another repository", ErrorCodes.TaskLaneOtherRepository, $"Lane '{laneId}' is not in the repository of task '{taskId}'.")
{
    public override IReadOnlyDictionary<string, string> Values { get; } = new ErrorValues { { "laneId", laneId }, { "taskId", taskId } };
}
