namespace Laneforge.Git.Transactions.Payloads;

internal sealed record StashPushUndo(string WorktreePath, string Message, string? PreviousTop) : GitJournalPayload;
