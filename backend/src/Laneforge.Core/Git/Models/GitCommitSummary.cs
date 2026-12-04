namespace Laneforge.Core.Git.Models;

internal sealed record GitCommitSummary(
    string Sha,
    string Subject,
    string Author,
    DateTimeOffset CommittedAt,
    IReadOnlyList<GitFileChange> Files);
