namespace Laneforge.Git.Transactions.Payloads;

internal sealed record StagedWorktreeUndo(string RepositoryPath, string StagingPath, string LockReason) : GitJournalPayload;
