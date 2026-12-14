namespace Laneforge.Git.Exceptions;

public sealed class GitFinalizeBlockedException(GitJournalEntry entry, string reason)
    : LaneforgeException(LaneforgeErrorKind.Conflict, "Git finalize blocked", GitErrorCodes.FinalizeBlocked, $"Finalize of git {entry.Command.ToText()} is blocked: {reason}")
{
    public GitJournalEntry Entry { get; } = entry;
    public string Reason { get; } = reason;
}
