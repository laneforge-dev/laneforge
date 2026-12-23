using Mediator;

namespace Laneforge.App.Tasks.Issues.Repositories;

public sealed record GetIssueRepositoriesQuery : IQuery<IReadOnlyList<Guid>>;
