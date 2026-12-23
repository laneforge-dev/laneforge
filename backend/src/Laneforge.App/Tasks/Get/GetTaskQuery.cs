using Laneforge.Contracts.Tasks.Models;
using Mediator;

namespace Laneforge.App.Tasks.Get;

public sealed record GetTaskQuery(Guid TaskId) : IQuery<TaskContract>;
