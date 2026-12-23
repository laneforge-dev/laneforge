namespace Laneforge.App.Workspaces.Repositories.Exceptions;

public sealed class TaskPrefixNotFoundException(string prefix)
    : LaneforgeException(LaneforgeErrorKind.NotFound, "Task prefix not found", ErrorCodes.TaskPrefixNotFound, $"The repository has no task prefix '{prefix}'.")
{
    public override IReadOnlyDictionary<string, string> Values { get; } = new ErrorValues { { "prefix", prefix } };
}
