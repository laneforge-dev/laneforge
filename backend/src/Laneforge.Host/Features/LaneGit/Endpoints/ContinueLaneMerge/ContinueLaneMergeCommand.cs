using Laneforge.Contracts.Features.LaneGit.Models;

namespace Laneforge.Host.Features.LaneGit.Endpoints.ContinueLaneMerge;

internal sealed record ContinueLaneMergeCommand(Guid RepositoryId, string LaneId) : ICommand<LaneGitResultContract>;
