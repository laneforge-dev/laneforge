namespace Laneforge.Git.GitHub;

internal static class GitHubCheckRollup
{
    private static readonly FrozenSet<string> Failing =
        FrozenSet.Create(StringComparer.OrdinalIgnoreCase, "FAILURE", "ERROR", "CANCELLED", "TIMED_OUT", "ACTION_REQUIRED", "STARTUP_FAILURE");

    private static readonly FrozenSet<string> Pending =
        FrozenSet.Create(StringComparer.OrdinalIgnoreCase, "PENDING", "EXPECTED", "QUEUED", "IN_PROGRESS", "WAITING", "REQUESTED");

    public static GitHubChecks Of(IReadOnlyList<GhCheckJson>? checks)
    {
        if (checks is null || checks.Count == 0)
        {
            return GitHubChecks.None;
        }

        var pending = false;
        foreach (var check in checks)
        {
            var outcome = check.Conclusion ?? check.State;
            if (outcome is not null && Failing.Contains(outcome))
            {
                return GitHubChecks.Failing;
            }

            if ((check.Status is { } status && !string.Equals(status, "COMPLETED", StringComparison.OrdinalIgnoreCase) && check.Conclusion is null)
                || (check.State is { } state && Pending.Contains(state))
                || (check.Status is { } queued && Pending.Contains(queued)))
            {
                pending = true;
            }
        }

        return pending ? GitHubChecks.Pending : GitHubChecks.Passing;
    }
}
