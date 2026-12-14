namespace Laneforge.Git.Models.History;

public sealed record GitCommit(string Sha, string Subject, string Author, DateTimeOffset CommittedAt, IReadOnlyList<GitFileChange> Files);
