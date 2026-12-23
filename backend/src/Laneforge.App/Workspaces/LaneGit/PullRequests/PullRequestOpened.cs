using Laneforge.App.Abstraction.Events;

namespace Laneforge.App.Workspaces.LaneGit.PullRequests;

internal sealed record PullRequestOpened(Guid LaneId) : IEvent;
