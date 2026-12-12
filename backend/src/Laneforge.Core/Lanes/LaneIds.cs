namespace Laneforge.Core.Lanes;

internal static class LaneIds
{
    private const string BranchPrefix = "branch:";

    public static string ForBranch(string branch)
    {
        ArgumentException.ThrowIfNullOrEmpty(branch);
        return BranchPrefix + branch;
    }

    public static bool TryGetBranch(string laneId, out string branch)
    {
        if (laneId.StartsWith(BranchPrefix, StringComparison.Ordinal))
        {
            branch = laneId[BranchPrefix.Length..];
            return branch.Length > 0;
        }

        branch = string.Empty;
        return false;
    }
}
