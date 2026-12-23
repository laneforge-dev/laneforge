using Laneforge.Contracts.Tasks.Models;

namespace Laneforge.Contracts.Tasks.Requests;

public sealed record UpdateTaskRequest(
    long Revision,
    string? Title = null,
    string? Description = null,
    TaskPriorityContract? Priority = null,
    IReadOnlyList<string>? Labels = null);
