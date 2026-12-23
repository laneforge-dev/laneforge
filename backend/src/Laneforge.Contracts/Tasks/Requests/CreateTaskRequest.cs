using Laneforge.Contracts.Tasks.Models;

namespace Laneforge.Contracts.Tasks.Requests;

public sealed record CreateTaskRequest(
    Guid RepositoryId,
    string? Title,
    string? Description = null,
    TaskStatusContract? Status = null,
    TaskPriorityContract? Priority = null,
    IReadOnlyList<string>? Labels = null,
    string? Prefix = null);
