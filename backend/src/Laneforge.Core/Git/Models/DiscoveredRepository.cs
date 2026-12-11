namespace Laneforge.Core.Git.Models;

internal sealed record DiscoveredRepository(
    string Path,
    string RelativePath,
    string? Branch,
    DateTimeOffset? LastCommitAt,
    string? BaseBranch);
