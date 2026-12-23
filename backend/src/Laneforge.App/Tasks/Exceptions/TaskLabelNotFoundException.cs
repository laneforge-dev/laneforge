namespace Laneforge.App.Tasks.Exceptions;

public sealed class TaskLabelNotFoundException(Guid labelId)
    : LaneforgeException(LaneforgeErrorKind.NotFound, "Label not found", ErrorCodes.TaskLabelNotFound, $"Label '{labelId}' was not found.")
{
    public override IReadOnlyDictionary<string, string> Values { get; } = new ErrorValues { { "labelId", labelId } };
}
