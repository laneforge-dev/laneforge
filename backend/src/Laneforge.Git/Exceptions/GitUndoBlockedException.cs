namespace Laneforge.Git.Exceptions;

public sealed class GitUndoBlockedException(GitJournalEntry entry, string reason)
    : LaneforgeException(LaneforgeErrorKind.Conflict, "Git undo blocked", GitErrorCodes.UndoBlocked, $"Undo of git {entry.Command.ToText()} is blocked: {reason}")
{
    public GitJournalEntry Entry { get; } = entry;
    public string Reason { get; } = reason;
}
