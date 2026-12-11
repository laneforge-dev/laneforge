using Laneforge.Contracts.Features.LaneGit.Models;

namespace Laneforge.Host.Features.LaneGit.Endpoints.MergeLaneLocally;

internal sealed record MergeLaneLocallyCommand(Guid RepositoryId, string LaneId) : ICommand<LaneGitResultContract>;
