using Laneforge.Contracts.Workspaces.Models;

namespace Laneforge.Contracts.Workspaces.Responses;

public sealed record GetLaneDiffResponse(
    Guid RepositoryId,
    Guid LaneId,
    string BaseBranch,
    string MergeBaseCommit,
    string HeadCommit,
    IReadOnlyList<ChangedFileContract> ChangedFiles);
