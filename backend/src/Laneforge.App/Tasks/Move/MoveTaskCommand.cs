using Laneforge.Contracts.Tasks.Models;
using Mediator;

namespace Laneforge.App.Tasks.Move;

public sealed record MoveTaskCommand(Guid TaskId, long Revision, TaskStatusContract Status, Guid? AfterTaskId, Guid? BeforeTaskId) : ICommand<TaskContract>;
