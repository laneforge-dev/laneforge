namespace Laneforge.Git.Models.Repositories;

public sealed record GitRepositorySummary(string Path, string? Branch, DateTimeOffset? LastCommitAt, string? BaseBranch);
