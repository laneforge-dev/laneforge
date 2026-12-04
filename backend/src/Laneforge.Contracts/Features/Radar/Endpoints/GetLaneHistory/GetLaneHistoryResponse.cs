using Laneforge.Contracts.Features.Radar.Models;

namespace Laneforge.Contracts.Features.Radar.Endpoints.GetLaneHistory;

public sealed record GetLaneHistoryResponse(
    Guid RepositoryId,
    string LaneId,
    IReadOnlyList<LaneCommitContract> Commits,
    IReadOnlyList<HistoryFileContract> Uncommitted,
    IReadOnlyList<LaneStashContract> Stashes);
