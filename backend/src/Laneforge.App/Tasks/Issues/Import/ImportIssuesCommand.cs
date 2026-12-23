using Laneforge.Contracts.Tasks.Models;
using Mediator;

namespace Laneforge.App.Tasks.Issues.Import;

public sealed record ImportIssuesCommand(Guid RepositoryId, IReadOnlyList<int>? Numbers) : ICommand<IReadOnlyList<TaskContract>>;
