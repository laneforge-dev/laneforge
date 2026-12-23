namespace Laneforge.Contracts.Workspaces.Models;

public sealed record LanePullRequestStatusContract(
    GitHubAvailabilityContract GitHub,
    string? Message,
    LanePullRequestContract? PullRequest);
