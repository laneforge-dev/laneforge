using Mediator;

namespace Laneforge.App.Tasks.Labels.Delete;

public sealed record DeleteTaskLabelCommand(Guid LabelId) : ICommand;
