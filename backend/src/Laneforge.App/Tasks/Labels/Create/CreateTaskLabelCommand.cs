using Laneforge.Contracts.Tasks.Models;
using Mediator;

namespace Laneforge.App.Tasks.Labels.Create;

public sealed record CreateTaskLabelCommand(Guid RepositoryId, string? Name, string? Color) : ICommand<TaskLabelContract>;
