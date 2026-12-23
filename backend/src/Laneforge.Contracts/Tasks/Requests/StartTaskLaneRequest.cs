namespace Laneforge.Contracts.Tasks.Requests;

public sealed record StartTaskLaneRequest(
    string? Agent,
    string? BranchName,
    string? Model = null,
    string? Instructions = null,
    string? PermissionMode = null,
    string? Effort = null,
    Guid? LaneId = null,
    IReadOnlyList<Guid>? AttachmentIds = null,
    string? LaneName = null,
    string? BaseBranch = null,
    bool StartAgent = true,
    IReadOnlyList<Guid>? AdditionalTaskIds = null);
