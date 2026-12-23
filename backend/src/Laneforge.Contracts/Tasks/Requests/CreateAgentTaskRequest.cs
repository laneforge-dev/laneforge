using Laneforge.Contracts.Tasks.Models;

namespace Laneforge.Contracts.Tasks.Requests;

public sealed record CreateAgentTaskRequest(
    string? Title,
    string? Description = null,
    TaskPriorityContract? Priority = null,
    IReadOnlyList<string>? Labels = null);
