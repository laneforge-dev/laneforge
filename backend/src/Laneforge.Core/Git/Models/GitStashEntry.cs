namespace Laneforge.Core.Git.Models;

internal sealed record GitStashEntry(
    string Reference,
    string Sha,
    string? Branch,
    string Message,
    DateTimeOffset CreatedAt,
    IReadOnlyList<GitFileChange> Files);
