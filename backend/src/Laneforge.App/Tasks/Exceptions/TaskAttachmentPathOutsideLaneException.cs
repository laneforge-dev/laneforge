namespace Laneforge.App.Tasks.Exceptions;

public sealed class TaskAttachmentPathOutsideLaneException(string path)
    : LaneforgeException(LaneforgeErrorKind.Invalid, "File outside the lane", ErrorCodes.TaskAttachmentPathOutsideLane, $"'{path}' is not a file inside the lane worktree.")
{
    public override IReadOnlyDictionary<string, string> Values { get; } = new ErrorValues { { "path", path } };
}
