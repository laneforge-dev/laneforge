namespace Laneforge.Git.Models.GitHub;

public sealed record GitHubPullRequestCreated(int? Number, string Url, bool AlreadyExisted);
