namespace Laneforge.Contracts.Features.Radar.Endpoints.GetLaneFile;

public sealed record GetLaneFileResponse(
    Guid RepositoryId,
    string LaneId,
    string Path,
    string MergeBaseCommit,
    string? Original,
    string? Modified,
    bool IsBinary,
    bool IsTooLarge);
