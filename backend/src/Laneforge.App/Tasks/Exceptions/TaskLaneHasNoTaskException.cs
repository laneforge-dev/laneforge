namespace Laneforge.App.Tasks.Exceptions;

public sealed class TaskLaneHasNoTaskException(Guid laneId)
    : LaneforgeException(LaneforgeErrorKind.NotFound, "Lane has no task", ErrorCodes.TaskLaneHasNoTask, $"Lane '{laneId}' is not linked to a task.")
{
    public override IReadOnlyDictionary<string, string> Values { get; } = new ErrorValues { { "laneId", laneId } };
}
