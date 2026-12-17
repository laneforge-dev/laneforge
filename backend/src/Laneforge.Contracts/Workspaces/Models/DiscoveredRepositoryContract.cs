namespace Laneforge.Contracts.Workspaces.Models;

public sealed record DiscoveredRepositoryContract(
    string Path,
    string Name,
    string RelativePath,
    string? Branch,
    DateTimeOffset? LastCommitAt,
    string? BaseBranch,
    Guid? RepositoryId);
