namespace Laneforge.Host.Features.Agents.Models;

internal sealed record SessionFolder(SessionFolderState State, Guid? RepositoryId, string? MainWorktreePath);
