using Laneforge.Contracts.Features.LaneGit.Models;

namespace Laneforge.Host.Features.LaneGit.Endpoints.PullLane;

internal sealed record PullLaneCommand(Guid RepositoryId, string LaneId, bool KeepConflicts) : ICommand<LaneGitResultContract>;
