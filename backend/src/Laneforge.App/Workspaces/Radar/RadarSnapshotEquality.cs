namespace Laneforge.App.Workspaces.Radar;

internal static class RadarSnapshotEquality
{
    public static bool Same(RadarSnapshot current, RadarSnapshot next)
    {
        if (!string.Equals(current.BaseCommit, next.BaseCommit, StringComparison.Ordinal)
            || !string.Equals(current.BaseBranch, next.BaseBranch, StringComparison.Ordinal)
            || !string.Equals(current.Error, next.Error, StringComparison.Ordinal)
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
                || !ReferenceEquals(before.Changes, after.Changes))
            {
                return false;
            }
        }

        return true;
    }
}
