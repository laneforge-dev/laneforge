namespace Laneforge.Git.Models.Repositories;

public sealed record GitStashEntry(string Reference, string Commit, string? Branch, string Message, DateTimeOffset CreatedAt, IReadOnlyList<GitFileChange> Files);
