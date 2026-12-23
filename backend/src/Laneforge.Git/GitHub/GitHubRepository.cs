namespace Laneforge.Git.GitHub;

internal sealed record GitHubRepository(IGitHubAuth Auth, IGitHubPr Pr, IGitHubIssues Issues) : IGitHubRepository;
