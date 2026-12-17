namespace Laneforge.Git.Models.Transactions;

public sealed record GitJournalEntry(GitCommand Command, GitJournalPhase Phase, string Payload);
