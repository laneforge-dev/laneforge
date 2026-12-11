using Laneforge.Contracts.Features.LaneGit.Models;

namespace Laneforge.Host.Features.LaneGit.Endpoints.DiscardLaneChanges;

internal sealed record DiscardLaneChangesCommand(Guid RepositoryId, string LaneId, IReadOnlyList<string> Paths) : ICommand<LaneGitResultContract>;
