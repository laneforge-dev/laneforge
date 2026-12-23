namespace Laneforge.App.Workspaces.Repositories.Exceptions;

public sealed class TaskPrefixIsDefaultException(string prefix)
    : LaneforgeException(LaneforgeErrorKind.Conflict, "Task prefix is the default", ErrorCodes.TaskPrefixIsDefault, $"{prefix} is the default task prefix. Make another prefix the default first.")
{
    public override IReadOnlyDictionary<string, string> Values { get; } = new ErrorValues { { "prefix", prefix } };
}
