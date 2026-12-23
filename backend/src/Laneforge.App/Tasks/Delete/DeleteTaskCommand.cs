using Laneforge.Contracts.Tasks.Models;
using Mediator;

namespace Laneforge.App.Tasks.Delete;

public sealed record DeleteTaskCommand(Guid TaskId, long Revision) : ICommand<TaskContract>;
