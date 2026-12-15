using Laneforge.App.Workspaces.Lanes.Models;
using Laneforge.Contracts.Workspaces.Models;
using Laneforge.Git.Models.Overlaps;
using Laneforge.Git.Models.Status;

namespace Laneforge.App.Workspaces.Lanes.Mapping;

internal static class LaneMapper
{
    public static LaneContract ToContract(LaneRecord lane, RadarLaneChanges? changes, bool deletionPending) =>
        new(
            lane.Id,
            lane.RepositoryId,
            lane.Name,
            lane.Kind,
            lane.Branch,
            lane.WorktreePath,
            changes?.HeadCommit ?? "",
            changes?.Divergence.Ahead ?? 0,
            changes?.Divergence.Behind ?? 0,
            changes?.HasUncommittedChanges ?? false,
            changes is null ? [] : ToContracts(changes.Files),
            null,
            lane.CreatedAt,
            lane.ArchivedAt,
            lane.MergedAt,
            deletionPending);

    public static FileChangeKindContract ToContract(GitChangeKind kind) => kind switch
    {
        GitChangeKind.Added => FileChangeKindContract.Added,
        GitChangeKind.Deleted => FileChangeKindContract.Deleted,
        _ => FileChangeKindContract.Modified
    };

    public static ChangedFileContract ToContract(RadarChangedFile file) =>
        new(file.Path, ToContract(file.Kind), file.Committed, file.Uncommitted, file.Additions, file.Deletions);

    public static IReadOnlyList<ChangedFileContract> ToContracts(IReadOnlyList<RadarChangedFile> files)
    {
        var result = new ChangedFileContract[files.Count];
        for (var index = 0; index < files.Count; index++)
        {
            result[index] = ToContract(files[index]);
        }

        return result;
    }
}
