namespace Laneforge.Git.Models.GitHub;

public sealed record GitHubAccess(GitHubAvailability Availability, string? ExecutablePath, string? Version, string? Message)
{
    public bool IsAvailable => Availability == GitHubAvailability.Available;
}
