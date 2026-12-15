using Laneforge.Contracts.Workspaces.Responses;
using Mediator;

namespace Laneforge.App.Workspaces.LaneGit.PullRequests.Create;

public sealed record CreatePullRequestCommand(Guid RepositoryId, Guid LaneId, string Title, string Body, bool Draft, bool Confirmed) : ICommand<CreatePullRequestResponse>;
