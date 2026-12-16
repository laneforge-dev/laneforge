using Laneforge.Contracts.Workspaces.Models;
using Laneforge.Git.Models.GitHub;

namespace Laneforge.App.Mappers;

internal static partial class Mapper
{
    public static LanePullRequestContract Map(GitHubPullRequest pullRequest) =>
        new(
            pullRequest.Number,
            pullRequest.Title,
            pullRequest.Url,
            Map(pullRequest.State),
            pullRequest.IsDraft,
            Map(pullRequest.Checks),
            Map(pullRequest.Review),
            pullRequest.Mergeable);
}
