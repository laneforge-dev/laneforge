namespace Laneforge.App.Workspaces.Repositories.Exceptions;

public sealed class TaskPrefixTakenException(string prefix)
    : LaneforgeException(LaneforgeErrorKind.Conflict, "Task prefix taken", ErrorCodes.TaskPrefixTaken, $"Task prefix '{prefix}' is used by another repository.")
{
    public override IReadOnlyDictionary<string, string> Values { get; } = new ErrorValues { { "prefix", prefix } };
}
