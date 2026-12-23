using Mediator;

namespace Laneforge.App.Tasks.EmptyTrash;

public sealed record EmptyTaskTrashCommand(Guid? RepositoryId) : ICommand<int>;
