using Laneforge.Contracts.Tasks.Models;
using Mediator;

namespace Laneforge.App.Tasks.CheckItem;

public sealed record CheckTaskItemCommand(Guid TaskId, int Index, bool Checked) : ICommand<TaskContract>;
