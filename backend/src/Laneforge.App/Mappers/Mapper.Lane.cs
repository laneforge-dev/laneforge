using Laneforge.App.Workspaces.Lanes.Models;
using Laneforge.Contracts.Workspaces.Models;
using Laneforge.Git.Models.Overlaps;
using Laneforge.Git.Models.Status;

namespace Laneforge.App.Mappers;

internal static partial class Mapper
{
    public static LaneContract Map(
        LaneRecord lane,
        string repositoryBaseBranch,
        RadarLaneChanges? changes,
        bool deletionPending,
        DisplayText? error = null,
        IReadOnlyList<string>? baseConflicts = null) =>
        new(
            lane.Id,
            lane.RepositoryId,
            lane.Name,
            lane.Kind,
            lane.Branch,
            lane.WorktreePath,
            lane.BaseBranch ?? repositoryBaseBranch,
            changes?.HeadCommit ?? "",
            changes?.Divergence.Ahead ?? 0,
            changes?.Divergence.Behind ?? 0,
            changes?.HasUncommittedChanges ?? false,
            changes is null ? [] : Map(changes.Files),
            Map(error),
            lane.CreatedAt,
            lane.ArchivedAt,
            lane.MergedAt,
            deletionPending,
            MapOperation(changes?.Operation ?? GitOperationKind.None),
            changes?.ConflictCount ?? 0,
            baseConflicts ?? []);

    public static LaneGitOperationContract MapOperation(GitOperationKind operation) =>
        operation switch
        {
            GitOperationKind.Merge => LaneGitOperationContract.Merge,
            GitOperationKind.Rebase => LaneGitOperationContract.Rebase,
            _ => LaneGitOperationContract.None
        };
}
