namespace Laneforge.App.Tasks.Exceptions;

public sealed class TaskIssueTakenException(int number, Guid taskId)
    : LaneforgeException(LaneforgeErrorKind.Conflict, "Issue already linked", ErrorCodes.TaskIssueTaken, $"GitHub issue #{number} is already linked to task '{taskId}'.")
{
    public override IReadOnlyDictionary<string, string> Values { get; } = new ErrorValues { { "number", number }, { "taskId", taskId } };
}
