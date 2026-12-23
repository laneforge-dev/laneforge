namespace Laneforge.App.Tasks.Exceptions;

public sealed class TaskLaneTakenException(Guid laneId, Guid taskId)
    : LaneforgeException(LaneforgeErrorKind.Conflict, "Lane already linked", ErrorCodes.TaskLaneTaken, $"Lane '{laneId}' already belongs to task '{taskId}'.")
{
    public override IReadOnlyDictionary<string, string> Values { get; } = new ErrorValues { { "laneId", laneId }, { "taskId", taskId } };
}
