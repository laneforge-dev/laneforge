namespace Laneforge.Git.Transactions.Payloads;

internal sealed record PendingRefUndo(string RepositoryPath, string Reference, string Commit) : GitJournalPayload;
