using Laneforge.Contracts.Features.LaneGit.Models;

namespace Laneforge.Host.Features.LaneGit.Endpoints.CommitLaneChanges;

internal sealed record CommitLaneChangesCommand(Guid RepositoryId, string LaneId, string Message, IReadOnlyList<string> Paths) : ICommand<LaneGitResultContract>;
