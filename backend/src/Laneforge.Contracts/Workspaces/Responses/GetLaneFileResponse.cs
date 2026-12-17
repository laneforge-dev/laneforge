using Laneforge.Contracts.Workspaces.Models;

namespace Laneforge.Contracts.Workspaces.Responses;

public sealed record GetLaneFileResponse(
    Guid RepositoryId,
    Guid LaneId,
    string Path,
    string MergeBaseCommit,
    string? Original,
    string? Modified,
    bool IsBinary,
    bool IsTooLarge);
