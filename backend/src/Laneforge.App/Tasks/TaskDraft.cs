using Laneforge.App.Tasks.Models;

namespace Laneforge.App.Tasks;

internal sealed record TaskDraft(
    Guid RepositoryId,
    string Title,
    string Description,
    TaskItemStatus Status,
    TaskPriority Priority,
    IReadOnlyList<string> Labels,
    Guid? SessionId,
    TaskIssueLink? Issue = null,
    string? Prefix = null);
