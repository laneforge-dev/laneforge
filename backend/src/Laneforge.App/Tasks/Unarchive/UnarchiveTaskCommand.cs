using Laneforge.Contracts.Tasks.Models;
using Mediator;

namespace Laneforge.App.Tasks.Unarchive;

public sealed record UnarchiveTaskCommand(Guid TaskId, long Revision) : ICommand<TaskContract>;
