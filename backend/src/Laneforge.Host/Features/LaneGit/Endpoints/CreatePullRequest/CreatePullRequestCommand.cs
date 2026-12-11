using Laneforge.Contracts.Features.LaneGit.Endpoints.CreatePullRequest;

namespace Laneforge.Host.Features.LaneGit.Endpoints.CreatePullRequest;

internal sealed record CreatePullRequestCommand(
    Guid RepositoryId,
    string LaneId,
    string Title,
    string Body,
    bool Draft,
    bool Confirmed) : ICommand<CreatePullRequestResponse>;
