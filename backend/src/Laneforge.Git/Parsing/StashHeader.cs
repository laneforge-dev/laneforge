namespace Laneforge.Git.Parsing;

internal sealed record StashHeader(string Reference, string Commit, string? Branch, string Message, DateTimeOffset CreatedAt);
