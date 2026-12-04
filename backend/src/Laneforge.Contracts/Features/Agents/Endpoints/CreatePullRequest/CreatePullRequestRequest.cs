namespace Laneforge.Contracts.Features.Agents.Endpoints.CreatePullRequest;

public sealed record CreatePullRequestRequest(string Title, string Body, bool Confirmed);
