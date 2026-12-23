using Laneforge.Contracts.Tasks.Models;
using Mediator;

namespace Laneforge.App.Tasks.Issues.List;

public sealed record GetRepositoryIssuesQuery(Guid RepositoryId) : IQuery<IReadOnlyList<GitHubIssueContract>>;
