namespace Laneforge.Git.Exceptions;

public sealed class GitUndoBlockedException(GitJournalEntry entry, GitBlockReason reason, string explanation, IReadOnlyDictionary<string, string>? values = null)
    : LaneforgeException(LaneforgeErrorKind.Conflict, "Git undo blocked", GitErrorCodes.UndoBlocked, $"Undo of git {entry.Command.ToText()} is blocked: {explanation}")
{
    public GitJournalEntry Entry { get; } = entry;
    public GitBlockReason Reason { get; } = reason;
    public override IReadOnlyDictionary<string, string> Values { get; } = new ErrorValues(values ?? ErrorValues.Empty)
    {
        { "command", entry.Command.ToText() },
        { ErrorValues.Reason, reason.ToText() }
    };
}
