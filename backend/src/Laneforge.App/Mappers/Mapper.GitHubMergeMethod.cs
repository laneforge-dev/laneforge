using Laneforge.Contracts.Workspaces.Models;
using Laneforge.Git.Models.GitHub;

namespace Laneforge.App.Mappers;

internal static partial class Mapper
{
    public static GitHubMergeMethod Map(PullRequestMergeMethodContract method) => method switch
    {
        PullRequestMergeMethodContract.Squash => GitHubMergeMethod.Squash,
        PullRequestMergeMethodContract.Rebase => GitHubMergeMethod.Rebase,
        _ => GitHubMergeMethod.Merge
    };
}
