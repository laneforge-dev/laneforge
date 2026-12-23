namespace Laneforge.Git.Abstraction.GitHub;

public interface IGitHubRepository
{
    IGitHubAuth Auth { get; }
    IGitHubPr Pr { get; }
    IGitHubIssues Issues { get; }
}
