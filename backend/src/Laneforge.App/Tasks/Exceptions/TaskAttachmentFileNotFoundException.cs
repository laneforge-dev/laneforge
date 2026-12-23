namespace Laneforge.App.Tasks.Exceptions;

public sealed class TaskAttachmentFileNotFoundException(string path)
    : LaneforgeException(LaneforgeErrorKind.NotFound, "File not found", ErrorCodes.TaskAttachmentFileNotFound, $"'{path}' does not exist in the lane worktree.")
{
    public override IReadOnlyDictionary<string, string> Values { get; } = new ErrorValues { { "path", path } };
}
