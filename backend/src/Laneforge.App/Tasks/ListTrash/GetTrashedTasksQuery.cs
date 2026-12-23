using Laneforge.Contracts.Tasks.Responses;
using Mediator;

namespace Laneforge.App.Tasks.ListTrash;

public sealed record GetTrashedTasksQuery(Guid? RepositoryId, string? Cursor, int Take) : IQuery<TaskPageResponse>;
