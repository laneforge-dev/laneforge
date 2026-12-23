namespace Laneforge.Git.Transactions.Payloads;

internal sealed record PublishBranchFinalize(string RepositoryPath, string PendingReference, string Branch, string Commit) : GitJournalPayload;
