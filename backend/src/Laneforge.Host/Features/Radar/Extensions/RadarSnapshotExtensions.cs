using Laneforge.Core.Git.Models;

namespace Laneforge.Host.Features.Radar.Extensions;

internal static class RadarSnapshotExtensions
{
    extension(RadarSnapshot snapshot)
    {
        internal RadarSnapshotContract ToContract() =>
            new(
                snapshot.RepositoryId,
                snapshot.BaseBranch,
                snapshot.BaseCommit,
                snapshot.AnalyzedAt,
                [.. snapshot.Lanes.Select(lane => lane.ToContract())],
                [.. snapshot.Overlaps.Select(overlap => overlap.ToContract())],
                snapshot.Error);
    }

    extension(Lane lane)
    {
        internal LaneContract ToContract() =>
            new(
                lane.Id,
                lane.Name,
                lane.Kind.ToContract(),
                lane.Branch,
                lane.WorktreePath,
                lane.IsMainWorktree,
                lane.HeadCommit,
                lane.AheadBy,
                lane.BehindBy,
                lane.HasUncommittedChanges,
                [.. lane.ChangedFiles.Select(file => file.ToContract())],
                lane.Error,
                null);
    }

    extension(ChangedFile file)
    {
        internal ChangedFileContract ToContract() =>
            new(file.Path, file.ChangeKind.ToContract(), file.Committed, file.Uncommitted, file.Additions, file.Deletions);
    }

    extension(Overlap overlap)
    {
        internal OverlapContract ToContract() =>
            new(
                overlap.Path,
                [.. overlap.Lanes.Select(lane => lane.ToContract())],
                overlap.Risk == OverlapRisk.High ? OverlapRiskContract.High : OverlapRiskContract.Low,
                overlap.Summary);
    }

    extension(OverlapLane lane)
    {
        internal OverlapLaneContract ToContract() =>
            new(lane.LaneId, lane.LaneName, lane.ChangeKind.ToContract(), lane.Committed, lane.Uncommitted);
    }

    extension(FileChangeKind kind)
    {
        internal FileChangeKindContract ToContract() => kind switch
        {
            FileChangeKind.Added => FileChangeKindContract.Added,
            FileChangeKind.Deleted => FileChangeKindContract.Deleted,
            _ => FileChangeKindContract.Modified
        };
    }

    extension(LaneKind kind)
    {
        internal LaneKindContract ToContract() => kind switch
        {
            LaneKind.Branch => LaneKindContract.Branch,
            _ => LaneKindContract.Worktree
        };
    }
}
