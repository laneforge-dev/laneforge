using Laneforge.Contracts.Features.Agents.Endpoints.CreatePullRequest;

namespace Laneforge.Host.Features.Agents.Endpoints.CreatePullRequest;

internal sealed record CreatePullRequestCommand(Guid AgentId, string Title, string Body, bool Confirmed)
    : ICommand<CreatePullRequestResponse>;
