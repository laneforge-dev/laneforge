using Laneforge.Contracts.Tasks.Models;
using Mediator;

namespace Laneforge.App.Tasks.Labels.List;

public sealed record GetTaskLabelsQuery(Guid RepositoryId) : IQuery<IReadOnlyList<TaskLabelContract>>;
