namespace Laneforge.App.Workspaces.Radar;

internal sealed class RadarSnapshotComparer : IEqualityComparer<RadarSnapshot>
{
    public static RadarSnapshotComparer Instance { get; } = new();

    public bool Equals(RadarSnapshot? current, RadarSnapshot? next)
    {
        if (current is null || next is null)
        {
            return ReferenceEquals(current, next);
        }

        if (current.RepositoryId != next.RepositoryId
            || !string.Equals(current.BaseCommit, next.BaseCommit, StringComparison.Ordinal)
            || !string.Equals(current.BaseBranch, next.BaseBranch, StringComparison.Ordinal)
            || !string.Equals(current.Error?.Text, next.Error?.Text, StringComparison.Ordinal)
            || current.Lanes.Count != next.Lanes.Count)
        {
            return false;
        }

        for (var index = 0; index < current.Lanes.Count; index++)
        {
            var before = current.Lanes[index];
            var after = next.Lanes[index];
            if (before.Lane.Id != after.Lane.Id
                || !string.Equals(before.Lane.Name, after.Lane.Name, StringComparison.Ordinal)
                || before.Lane.ArchivedAt != after.Lane.ArchivedAt
                || before.Lane.MergedAt != after.Lane.MergedAt
                || before.DeletionPending != after.DeletionPending
                || !string.Equals(before.Error?.Text, after.Error?.Text, StringComparison.Ordinal)
                || !SameChanges(before, after)
                || !SameConflicts(before.BaseConflicts, after.BaseConflicts))
            {
                return false;
            }
        }

        return true;
    }

    public int GetHashCode(RadarSnapshot snapshot) =>
        HashCode.Combine(snapshot.RepositoryId, snapshot.BaseBranch, snapshot.BaseCommit, snapshot.Error?.Text, snapshot.Lanes.Count);

    private static bool SameConflicts(IReadOnlyList<string>? before, IReadOnlyList<string>? after) =>
        (before ?? []).SequenceEqual(after ?? [], StringComparer.Ordinal);

    private static bool SameChanges(RadarLane before, RadarLane after) =>
        ReferenceEquals(before.Changes, after.Changes)
        || after.Error is not null && string.Equals(before.Changes.HeadCommit, after.Changes.HeadCommit, StringComparison.Ordinal);
}
