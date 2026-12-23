using Laneforge.Contracts.Tasks.Responses;
using Mediator;

namespace Laneforge.App.Tasks.StartLane;

public sealed record StartTaskLaneCommand(
    IReadOnlyList<Guid> TaskIds,
    string? Agent,
    string? Model,
    string? BranchName,
    string? Instructions,
    string? PermissionMode,
    string? Effort = null,
    Guid? LaneId = null,
    IReadOnlyList<Guid>? AttachmentIds = null,
    string? LaneName = null,
    string? BaseBranch = null,
    bool StartAgent = true) : ICommand<StartTaskLaneResponse>;
