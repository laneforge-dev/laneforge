using Laneforge.Contracts.Tasks.Responses;
using Mediator;

namespace Laneforge.App.Tasks.ListArchived;

public sealed record GetArchivedTasksQuery(Guid? RepositoryId, string? Cursor, int Take) : IQuery<TaskPageResponse>;
