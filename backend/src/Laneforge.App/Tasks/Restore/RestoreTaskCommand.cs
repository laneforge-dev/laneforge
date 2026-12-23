using Laneforge.Contracts.Tasks.Models;
using Mediator;

namespace Laneforge.App.Tasks.Restore;

public sealed record RestoreTaskCommand(Guid TaskId, long Revision) : ICommand<TaskContract>;
