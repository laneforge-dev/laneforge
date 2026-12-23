using Laneforge.App.Mappers;
using Laneforge.Contracts.Tasks.Models;
using Mediator;

namespace Laneforge.App.Tasks.Issues.List;

internal sealed class GetRepositoryIssuesHandler(TaskIssueSource issues) : IQueryHandler<GetRepositoryIssuesQuery, IReadOnlyList<GitHubIssueContract>>
{
    public async ValueTask<IReadOnlyList<GitHubIssueContract>> Handle(GetRepositoryIssuesQuery query, CancellationToken cancellationToken)
    {
        var repository = await issues.RepositoryAsync(query.RepositoryId, cancellationToken);
        var open = await issues.ListOpenAsync(repository, cancellationToken);
        var imported = await issues.ImportedAsync(repository.Id, cancellationToken);
        var result = new List<GitHubIssueContract>(open.Count);
        foreach (var issue in open)
        {
            result.Add(Mapper.Map(issue, imported.TryGetValue(issue.NodeId, out var task) && task is { ArchivedAt: null, DeletedAt: null }));
        }

        return result;
    }
}
