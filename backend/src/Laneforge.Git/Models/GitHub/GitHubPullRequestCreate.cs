namespace Laneforge.Git.Models.GitHub;

public sealed record GitHubPullRequestCreate(string BaseBranch, string HeadBranch, string Title, string Body, bool Draft);
