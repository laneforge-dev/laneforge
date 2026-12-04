namespace Laneforge.Contracts.Features.Radar.Models;

public sealed record LaneRevisionFileContract(
    Guid RepositoryId,
    string LaneId,
    string Path,
    string Commit,
    string? ParentCommit,
    string? Original,
    string? Modified,
    bool IsBinary,
    bool IsTooLarge);
