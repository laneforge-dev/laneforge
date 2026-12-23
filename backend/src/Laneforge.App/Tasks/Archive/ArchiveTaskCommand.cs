using Laneforge.Contracts.Tasks.Models;
using Mediator;

namespace Laneforge.App.Tasks.Archive;

public sealed record ArchiveTaskCommand(Guid TaskId, long Revision) : ICommand<TaskContract>;
