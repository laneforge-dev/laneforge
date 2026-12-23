namespace Laneforge.App.Tasks.Exceptions;

public sealed class TaskIssueNotFoundException(int number)
    : LaneforgeException(LaneforgeErrorKind.NotFound, "Issue not found", ErrorCodes.TaskIssueNotFound, $"GitHub issue #{number} was not found.")
{
    public override IReadOnlyDictionary<string, string> Values { get; } = new ErrorValues { { "number", number } };
}
