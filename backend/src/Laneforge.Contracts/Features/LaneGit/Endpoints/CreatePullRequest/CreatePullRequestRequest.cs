namespace Laneforge.Contracts.Features.LaneGit.Endpoints.CreatePullRequest;

public sealed record CreatePullRequestRequest(string Title, string Body, bool Confirmed, bool Draft = false);
