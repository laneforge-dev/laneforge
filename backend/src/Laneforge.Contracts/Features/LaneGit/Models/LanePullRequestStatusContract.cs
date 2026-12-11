namespace Laneforge.Contracts.Features.LaneGit.Models;

public sealed record LanePullRequestStatusContract(
    GitHubAvailabilityContract GitHub,
    string? Message,
    LanePullRequestContract? PullRequest);
