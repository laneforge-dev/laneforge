using Laneforge.Contracts.Workspaces.Models;
using Mediator;

namespace Laneforge.App.Workspaces.Lanes.Create;

public sealed record CreateLaneCommand(Guid RepositoryId, string Name, string? BaseBranch, string? Branch = null, string? BranchSeed = null) : ICommand<LaneContract>;
