using Mediator;

namespace Laneforge.App.Tasks.Purge;

public sealed record PurgeTaskCommand(Guid TaskId) : ICommand;
