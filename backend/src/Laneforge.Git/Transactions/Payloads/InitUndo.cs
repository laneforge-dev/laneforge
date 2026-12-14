namespace Laneforge.Git.Transactions.Payloads;

internal sealed record InitUndo(string Path, string GitDirectory, string InitialCommitMessage) : GitJournalPayload;
