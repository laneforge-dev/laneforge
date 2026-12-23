using Laneforge.Contracts.Tasks.Models;
using Mediator;

namespace Laneforge.App.Tasks.Labels.Update;

public sealed record UpdateTaskLabelCommand(Guid LabelId, string? Name, string? Color) : ICommand<TaskLabelContract>;
