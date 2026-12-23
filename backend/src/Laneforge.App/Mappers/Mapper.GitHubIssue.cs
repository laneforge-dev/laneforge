using Laneforge.Contracts.Tasks.Models;
using Laneforge.Git.Models.GitHub;

namespace Laneforge.App.Mappers;

internal static partial class Mapper
{
    public static GitHubIssueContract Map(GitHubIssue issue, bool imported) =>
        new(issue.Number, issue.NodeId, issue.Title, issue.Url, issue.Labels, imported);
}
