namespace Laneforge.Git.Transactions.Payloads;

internal sealed record CommitUndo(string WorktreePath, string? PreviousHead) : GitJournalPayload;
