namespace Laneforge.App.Tasks.Exceptions;

public sealed class TaskLabelNameTakenException(string name)
    : LaneforgeException(LaneforgeErrorKind.Conflict, "Label name taken", ErrorCodes.TaskLabelNameTaken, $"The repository already has a label named '{name}'.")
{
    public override IReadOnlyDictionary<string, string> Values { get; } = new ErrorValues { { "name", name } };
}
