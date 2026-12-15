namespace Laneforge.Contracts.Workspaces.Models;

public sealed record LaneRevisionFileContract(
    Guid RepositoryId,
    Guid LaneId,
    string Path,
    string Commit,
    string? ParentCommit,
    string? Original,
    string? Modified,
    bool IsBinary,
    bool IsTooLarge);
