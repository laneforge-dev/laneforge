namespace Laneforge.Git.Abstraction.GitHub;

public interface IGitHub
{
    Task<GitHubInstallation> InspectAsync(CancellationToken cancellationToken);
    IGitHubRepository In(string path, string? executablePath = null);
}
