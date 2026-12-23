using Laneforge.Contracts.Workspaces.Models;

namespace Laneforge.Contracts.Workspaces.Responses;

public sealed record GetLaneHistoryResponse(
    Guid RepositoryId,
    Guid LaneId,
    IReadOnlyList<LaneCommitContract> Commits,
    IReadOnlyList<HistoryFileContract> Uncommitted,
    IReadOnlyList<LaneStashContract> Stashes,
    bool HasMoreCommits);
