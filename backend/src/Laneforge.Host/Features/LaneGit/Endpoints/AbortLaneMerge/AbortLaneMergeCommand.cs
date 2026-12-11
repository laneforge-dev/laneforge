using Laneforge.Contracts.Features.LaneGit.Models;

namespace Laneforge.Host.Features.LaneGit.Endpoints.AbortLaneMerge;

internal sealed record AbortLaneMergeCommand(Guid RepositoryId, string LaneId) : ICommand<LaneGitResultContract>;
