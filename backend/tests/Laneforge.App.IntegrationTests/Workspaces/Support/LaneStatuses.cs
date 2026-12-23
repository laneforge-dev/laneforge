using Laneforge.Git.Models.Status;

namespace Laneforge.App.IntegrationTests.Workspaces.Support;

internal static class LaneStatuses
{
    public static GitStatus Clean(string branch, GitUpstream? upstream) =>
        new(branch, "0123456789abcdef0123456789abcdef01234567", null, upstream, null, [], GitOperationKind.None, [], false, []);
}
