namespace Laneforge.Git.Transactions.Payloads;

internal sealed record MergeUndo(string WorktreePath, string? PreviousHead, string MergedCommit) : GitJournalPayload;
