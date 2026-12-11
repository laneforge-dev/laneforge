using Laneforge.Contracts.Features.LaneGit.Models;

namespace Laneforge.Host.Features.LaneGit.Endpoints.PushLane;

internal sealed record PushLaneCommand(Guid RepositoryId, string LaneId) : ICommand<LaneGitResultContract>;
