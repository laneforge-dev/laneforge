using Laneforge.Contracts.Features.Radar.Models;

namespace Laneforge.Contracts.Features.Radar.Endpoints.GetLaneDiff;

public sealed record GetLaneDiffResponse(
    Guid RepositoryId,
    string LaneId,
    string BaseBranch,
    string MergeBaseCommit,
    string HeadCommit,
    IReadOnlyList<ChangedFileContract> ChangedFiles);
