namespace Laneforge.Git.Transactions.Payloads;

internal sealed record StagedWorktreeFinalize(string RepositoryPath, string StagingPath, string FinalPath, string Branch, string LockReason) : GitJournalPayload;
