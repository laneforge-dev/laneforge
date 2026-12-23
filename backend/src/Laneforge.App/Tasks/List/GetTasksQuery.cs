using Laneforge.Contracts.Tasks.Models;
using Mediator;

namespace Laneforge.App.Tasks.List;

public sealed record GetTasksQuery(Guid? RepositoryId) : IQuery<IReadOnlyList<TaskContract>>;
