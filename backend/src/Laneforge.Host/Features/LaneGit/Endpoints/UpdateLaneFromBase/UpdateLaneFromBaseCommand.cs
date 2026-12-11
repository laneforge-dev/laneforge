using Laneforge.Contracts.Features.LaneGit.Models;

namespace Laneforge.Host.Features.LaneGit.Endpoints.UpdateLaneFromBase;

internal sealed record UpdateLaneFromBaseCommand(Guid RepositoryId, string LaneId, bool KeepConflicts) : ICommand<LaneGitResultContract>;
