using Laneforge.App.Abstraction;
using Laneforge.Contracts.Tasks.Models;

namespace Laneforge.App.Tasks.Exceptions;

public sealed class TaskRevisionConflictException(Guid taskId, long revision, TaskContract current)
    : LaneforgeException(LaneforgeErrorKind.Conflict, "Task changed", ErrorCodes.TaskRevisionConflict, $"Task '{taskId}' changed since revision {revision}."), ICurrentState
{
    public TaskContract Current { get; } = current;

    object ICurrentState.Current => Current;

    public override IReadOnlyDictionary<string, string> Values { get; } = new ErrorValues { { "taskId", taskId }, { "revision", revision } };
}
